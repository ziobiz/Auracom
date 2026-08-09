import bcrypt from "bcryptjs";
import { SignJWT, jwtVerify } from "jose";

export type JwtPayload = {
  sub: string;
  loginId: string;
  displayName: string;
  role: string;
  orgId: string;
  orgLevel: string;
  orgPath: string;
};

function secretKey() {
  const secret = process.env.JWT_SECRET;
  if (!secret || secret.length < 16) {
    throw new Error("JWT_SECRET must be set (min 16 chars)");
  }
  return new TextEncoder().encode(secret);
}

export async function hashPassword(password: string) {
  return bcrypt.hash(password, 10);
}

export async function verifyPassword(password: string, hash: string) {
  return bcrypt.compare(password, hash);
}

export async function signToken(payload: JwtPayload, expiresIn = "12h") {
  return new SignJWT({ ...payload })
    .setProtectedHeader({ alg: "HS256" })
    .setSubject(payload.sub)
    .setIssuedAt()
    .setExpirationTime(expiresIn)
    .sign(secretKey());
}

export async function verifyToken(token: string): Promise<JwtPayload> {
  const { payload } = await jwtVerify(token, secretKey());
  return {
    sub: String(payload.sub),
    loginId: String(payload.loginId),
    displayName: String(payload.displayName),
    role: String(payload.role),
    orgId: String(payload.orgId),
    orgLevel: String(payload.orgLevel),
    orgPath: String(payload.orgPath),
  };
}
