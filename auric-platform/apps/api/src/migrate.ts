import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { hashPassword } from "./auth.js";
import { getPool, query } from "./db.js";

const __dirname = path.dirname(fileURLToPath(import.meta.url));

async function applySqlFile(filePath: string) {
  const sql = fs.readFileSync(filePath, "utf8");
  await getPool().query(sql);
}

async function seed() {
  const existing = await query(`SELECT id FROM org_units WHERE code = 'HQ' LIMIT 1`);
  if (existing.rows[0]) {
    console.log("Seed skipped: HQ already exists");
    return;
  }
  const hq = await query<{ id: string }>(
    `INSERT INTO org_units (code, name, level, parent_id, path)
     VALUES ('HQ', 'Auric HQ', 'HEAD_OFFICE', NULL, '/HQ/')
     RETURNING id`,
  );
  const hqId = hq.rows[0].id;
  const dist = await query<{ id: string }>(
    `INSERT INTO org_units (code, name, level, parent_id, path)
     VALUES ('D001', 'Demo Distributor', 'MASTER_DISTRIBUTOR', $1, '/HQ/D001/')
     RETURNING id`,
    [hqId],
  );
  const branch = await query<{ id: string }>(
    `INSERT INTO org_units (code, name, level, parent_id, path)
     VALUES ('B001', 'Demo Branch', 'REGIONAL_BRANCH', $1, '/HQ/D001/B001/')
     RETURNING id`,
    [dist.rows[0].id],
  );
  const merOrg = await query<{ id: string }>(
    `INSERT INTO org_units (code, name, level, parent_id, path)
     VALUES ('M001', 'Demo Merchant', 'MERCHANT', $1, '/HQ/D001/B001/M001/')
     RETURNING id`,
    [branch.rows[0].id],
  );
  await query(
    `INSERT INTO merchants (org_id, parent_org_id, name, plan_code, site_token_hint)
     VALUES ($1, $2, 'Demo Merchant', 'PREPAID', 'M001')`,
    [merOrg.rows[0].id, branch.rows[0].id],
  );
  const passwordHash = await hashPassword(process.env.SEED_ADMIN_PASSWORD || "admin");
  await query(
    `INSERT INTO users (login_id, password_hash, display_name, org_id, role, locale)
     VALUES ('admin', $1, 'Admin', $2, 'SUPER_ADMIN', 'ko')`,
    [passwordHash, hqId],
  );
  console.log("Seed complete: admin / (SEED_ADMIN_PASSWORD or admin)");
}

async function main() {
  const sqlDir = path.resolve(__dirname, "../sql");
  await applySqlFile(path.join(sqlDir, "001_init.sql"));
  await query(`INSERT INTO schema_migrations (id) VALUES ('001_init') ON CONFLICT DO NOTHING`);
  await seed();
  await getPool().end();
  console.log("Migration done");
}

main().catch((err) => {
  console.error(err);
  process.exit(1);
});
