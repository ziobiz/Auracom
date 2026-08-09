import type { FastifyInstance } from "fastify";
import { z } from "zod";
import { query } from "../db.js";
import { isHq, requireAuth } from "../middleware.js";

export async function orgRoutes(app: FastifyInstance) {
  app.get("/v1/orgs", { preHandler: requireAuth }, async (req) => {
    const user = req.user!;
    const params: unknown[] = [];
    let where = "WHERE status = 'ACTIVE'";
    if (!isHq(user)) {
      params.push(`${user.orgPath}%`);
      where += ` AND path LIKE $${params.length}`;
    }
    const { rows } = await query(
      `SELECT id, code, name, level::text AS level, parent_id, path, status, created_at
       FROM org_units ${where}
       ORDER BY path ASC`,
      params,
    );
    return { items: rows };
  });

  app.post("/v1/orgs", { preHandler: requireAuth }, async (req, reply) => {
    const user = req.user!;
    if (!isHq(user) && user.role !== "ORG_ADMIN") {
      return reply.code(403).send({ error: "FORBIDDEN", message: "No permission to create org" });
    }
    const schema = z.object({
      code: z.string().min(2).max(64),
      name: z.string().min(1).max(200),
      level: z.enum([
        "MASTER_DISTRIBUTOR",
        "REGIONAL_BRANCH",
        "AGENCY",
        "SALES_OFFICE",
        "MERCHANT",
      ]),
      parentId: z.string().uuid(),
    });
    const parsed = schema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({ error: "VALIDATION", message: "Invalid body" });
    }
    const { code, name, level, parentId } = parsed.data;
    const parent = await query<{ id: string; path: string; level: string }>(
      `SELECT id, path, level::text AS level FROM org_units WHERE id = $1 AND status = 'ACTIVE'`,
      [parentId],
    );
    if (!parent.rows[0]) {
      return reply.code(404).send({ error: "PARENT_NOT_FOUND" });
    }
    if (!isHq(user) && !parent.rows[0].path.startsWith(user.orgPath)) {
      return reply.code(403).send({ error: "FORBIDDEN", message: "Parent outside your tree" });
    }
    const path = `${parent.rows[0].path}${code}/`;
    const { rows } = await query(
      `INSERT INTO org_units (code, name, level, parent_id, path)
       VALUES ($1, $2, $3::org_level, $4, $5)
       RETURNING id, code, name, level::text AS level, parent_id, path, status, created_at`,
      [code, name, level, parentId, path],
    );
    return { item: rows[0] };
  });
}
