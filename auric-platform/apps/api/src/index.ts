import cors from "@fastify/cors";
import Fastify from "fastify";
import { authRoutes } from "./routes/auth.js";
import { healthRoutes } from "./routes/health.js";
import { merchantRoutes } from "./routes/merchants.js";
import { orgRoutes } from "./routes/orgs.js";

const port = Number(process.env.PORT || 4000);
const host = process.env.HOST || "127.0.0.1";

async function main() {
  const app = Fastify({ logger: true });

  await app.register(cors, {
    origin: [
      "https://ops.auricism.com",
      "https://www.auricism.com",
      "http://localhost:3001",
      "http://127.0.0.1:3001",
    ],
    credentials: true,
  });

  await app.register(healthRoutes);
  await app.register(authRoutes);
  await app.register(orgRoutes);
  await app.register(merchantRoutes);

  await app.listen({ port, host });
  console.log(`auric-api listening on ${host}:${port}`);
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
