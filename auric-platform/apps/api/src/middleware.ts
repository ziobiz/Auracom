import type { FastifyReply, FastifyRequest } from "fastify";
import { verifyToken, type JwtPayload } from "./auth.js";

declare module "fastify" {
  interface FastifyRequest {
    user?: JwtPayload;
  }
}

export async function requireAuth(req: FastifyRequest, reply: FastifyReply) {
  const header = req.headers.authorization;
  if (!header?.startsWith("Bearer ")) {
    return reply.code(401).send({ error: "UNAUTHORIZED", message: "Missing bearer token" });
  }
  try {
    req.user = await verifyToken(header.slice(7));
  } catch {
    return reply.code(401).send({ error: "UNAUTHORIZED", message: "Invalid or expired token" });
  }
}

export function isHq(user: JwtPayload) {
  return user.role === "SUPER_ADMIN" || user.orgLevel === "HEAD_OFFICE";
}
