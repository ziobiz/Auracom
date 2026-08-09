import type { FastifyInstance } from "fastify";
import { query } from "../db.js";
import { isHq, requireAuth } from "../middleware.js";

export async function healthRoutes(app: FastifyInstance) {
  app.get("/healthz", async () => ({ ok: true, service: "auric-api" }));

  app.get("/v1/health", async (_req, reply) => {
    try {
      await query("SELECT 1");
      return { ok: true, db: true };
    } catch {
      return reply.code(503).send({ ok: false, db: false });
    }
  });

  app.get("/v1/dashboard/summary", { preHandler: requireAuth }, async (req) => {
    const user = req.user!;
    const params: unknown[] = [];
    let orgFilter = "";
    let merFilter = "";
    if (!isHq(user)) {
      params.push(`${user.orgPath}%`);
      orgFilter = `AND path LIKE $1`;
      merFilter = `AND po.path LIKE $1`;
    }
    const orgs = await query(
      `SELECT COUNT(*)::int AS c FROM org_units WHERE status='ACTIVE' ${orgFilter}`,
      params,
    );
    const merchants = await query(
      `SELECT COUNT(*)::int AS c FROM merchants m
       JOIN org_units po ON po.id = m.parent_org_id
       WHERE m.status='ACTIVE' ${merFilter}`,
      params,
    );
    const users = await query(
      `SELECT COUNT(*)::int AS c FROM users u
       JOIN org_units o ON o.id = u.org_id
       WHERE u.status='ACTIVE' ${orgFilter ? "AND o.path LIKE $1" : ""}`,
      params,
    );
    return {
      orgs: orgs.rows[0]?.c ?? 0,
      merchants: merchants.rows[0]?.c ?? 0,
      users: users.rows[0]?.c ?? 0,
    };
  });
}
