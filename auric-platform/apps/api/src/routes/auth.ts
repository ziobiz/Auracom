import type { FastifyInstance } from "fastify";
import { z } from "zod";
import { signToken, verifyPassword } from "../auth.js";
import { query } from "../db.js";
import { requireAuth } from "../middleware.js";

const loginSchema = z.object({
  loginId: z.string().min(1),
  password: z.string().min(1),
});

export async function authRoutes(app: FastifyInstance) {
  app.post("/v1/auth/login", async (req, reply) => {
    const parsed = loginSchema.safeParse(req.body);
    if (!parsed.success) {
      return reply.code(400).send({ error: "VALIDATION", message: "Invalid body" });
    }
    const { loginId, password } = parsed.data;
    const { rows } = await query<{
      id: string;
      login_id: string;
      password_hash: string;
      display_name: string;
      role: string;
      org_id: string;
      locale: string;
      status: string;
      org_level: string;
      org_path: string;
      org_name: string;
    }>(
      `SELECT u.id, u.login_id, u.password_hash, u.display_name, u.role, u.org_id, u.locale, u.status,
              o.level::text AS org_level, o.path AS org_path, o.name AS org_name
       FROM users u
       JOIN org_units o ON o.id = u.org_id
       WHERE u.login_id = $1`,
      [loginId],
    );
    const user = rows[0];
    if (!user || user.status !== "ACTIVE") {
      return reply.code(401).send({ error: "INVALID_CREDENTIALS", message: "Invalid login or password" });
    }
    const ok = await verifyPassword(password, user.password_hash);
    if (!ok) {
      return reply.code(401).send({ error: "INVALID_CREDENTIALS", message: "Invalid login or password" });
    }
    const token = await signToken({
      sub: user.id,
      loginId: user.login_id,
      displayName: user.display_name,
      role: user.role,
      orgId: user.org_id,
      orgLevel: user.org_level,
      orgPath: user.org_path,
    });
    return {
      token,
      user: {
        id: user.id,
        loginId: user.login_id,
        displayName: user.display_name,
        role: user.role,
        locale: user.locale,
        org: {
          id: user.org_id,
          name: user.org_name,
          level: user.org_level,
          path: user.org_path,
        },
      },
    };
  });

  app.get("/v1/auth/me", { preHandler: requireAuth }, async (req) => {
    const u = req.user!;
    const { rows } = await query<{
      id: string;
      login_id: string;
      display_name: string;
      role: string;
      locale: string;
      org_id: string;
      org_name: string;
      org_level: string;
      org_path: string;
    }>(
      `SELECT u.id, u.login_id, u.display_name, u.role, u.locale, u.org_id,
              o.name AS org_name, o.level::text AS org_level, o.path AS org_path
       FROM users u JOIN org_units o ON o.id = u.org_id WHERE u.id = $1`,
      [u.sub],
    );
    const me = rows[0];
    if (!me) return { error: "NOT_FOUND" };
    return {
      user: {
        id: me.id,
        loginId: me.login_id,
        displayName: me.display_name,
        role: me.role,
        locale: me.locale,
        org: {
          id: me.org_id,
          name: me.org_name,
          level: me.org_level,
          path: me.org_path,
        },
      },
    };
  });
}
