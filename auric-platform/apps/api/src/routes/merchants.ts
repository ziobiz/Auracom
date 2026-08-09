import type { FastifyInstance } from "fastify";
import { z } from "zod";
import { query } from "../db.js";
import { isHq, requireAuth } from "../middleware.js";

export async function merchantRoutes(app: FastifyInstance) {
  app.get("/v1/merchants", { preHandler: requireAuth }, async (req) => {
    const user = req.user!;
    const params: unknown[] = [];
    let where = "WHERE m.status = 'ACTIVE'";
    if (!isHq(user)) {
      params.push(`${user.orgPath}%`);
      where += ` AND po.path LIKE $${params.length}`;
    }
    const { rows } = await query(
      `SELECT m.id, m.name, m.plan_code, m.status, m.site_token_hint, m.created_at,
              m.org_id, m.parent_org_id,
              o.code AS org_code, o.path AS org_path,
              po.name AS parent_name, po.path AS parent_path
       FROM merchants m
       JOIN org_units o ON o.id = m.org_id
       JOIN org_units po ON po.id = m.parent_org_id
       ${where}
       ORDER BY m.created_at DESC`,
      params,
    );
    return { items: rows };
  });

  app.post("/v1/merchants", { preHandler: requireAuth }, async (req, reply) => {
    const user = req.user!;
    const schema = z.object({
      code: z.string().min(2).max(64),
      name: z.string().min(1).max(200),
      parentOrgId: z.string().uuid(),
      planCode: z.enum(["PREPAID", "FLAT_UNLIMITED", "PER_USE"]).default("PREPAID"),
    });
    const parsed = schema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({ error: "VALIDATION", message: "Invalid body" });
    }
    const { code, name, parentOrgId, planCode } = parsed.data;
    const parent = await query<{ id: string; path: string }>(
      `SELECT id, path FROM org_units WHERE id = $1 AND status = 'ACTIVE'`,
      [parentOrgId],
    );
    if (!parent.rows[0]) {
      return reply.code(404).send({ error: "PARENT_NOT_FOUND" });
    }
    if (!isHq(user) && !parent.rows[0].path.startsWith(user.orgPath)) {
      return reply.code(403).send({ error: "FORBIDDEN" });
    }
    const client = await (await import("../db.js")).getPool().connect();
    try {
      await client.query("BEGIN");
      const path = `${parent.rows[0].path}${code}/`;
      const orgIns = await client.query(
        `INSERT INTO org_units (code, name, level, parent_id, path)
         VALUES ($1, $2, 'MERCHANT', $3, $4)
         RETURNING id`,
        [code, name, parentOrgId, path],
      );
      const orgId = orgIns.rows[0].id as string;
      const hint = code.slice(0, 8).toUpperCase();
      const merIns = await client.query(
        `INSERT INTO merchants (org_id, parent_org_id, name, plan_code, site_token_hint)
         VALUES ($1, $2, $3, $4, $5)
         RETURNING id, name, plan_code, status, site_token_hint, org_id, parent_org_id, created_at`,
        [orgId, parentOrgId, name, planCode, hint],
      );
      await client.query("COMMIT");
      return { item: merIns.rows[0] };
    } catch (e) {
      await client.query("ROLLBACK");
      throw e;
    } finally {
      client.release();
    }
  });
}
