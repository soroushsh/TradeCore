"use server";
import { cookies } from "next/headers";
import { revalidatePath } from "next/cache";
import { redirect } from "next/navigation";

const api = process.env.TRADECORE_API_URL ?? "https://localhost:7174";
const cookieOptions = { httpOnly: true, secure: true, sameSite: "strict" as const, path: "/" };

async function storeSession(response: Response) {
  const cookie = response.headers.getSetCookie().find((value) => value.startsWith("tradecore_refresh="));
  if (!cookie) return false;
  const token = decodeURIComponent(cookie.split(";", 1)[0].slice("tradecore_refresh=".length));
  const body = await response.json() as { accessToken: string };
  const store = await cookies();
  store.set("tradecore-session", body.accessToken, { ...cookieOptions, maxAge: 14 * 60 });
  store.set("tradecore-refresh", token, { ...cookieOptions, maxAge: 7 * 86400 });
  return true;
}
async function accessToken() {
  const store = await cookies();
  const access = store.get("tradecore-session")?.value;
  if (access) return access;
  const refresh = store.get("tradecore-refresh")?.value;
  if (!refresh) return undefined;
  const response = await fetch(`${api}/api/v1/auth/refresh`, { method: "POST", headers: { Cookie: `tradecore_refresh=${encodeURIComponent(refresh)}` }, cache: "no-store" });
  if (!response.ok || !(await storeSession(response))) return undefined;
  return (await cookies()).get("tradecore-session")?.value;
}
export async function changeLanguage(formData: FormData) {
  const language = formData.get("language");
  if (language !== "fa-IR" && language !== "en-US") return;
  const store = await cookies();
  if (store.has("tradecore-refresh")) {
    try {
      const access = await accessToken();
      if (!access) redirect("/?error=session");
      const headers = { Authorization: `Bearer ${access}` };
      const profile = await fetch(`${api}/api/v1/users/me`, { headers, cache: "no-store" });
      if (!profile.ok) redirect("/?error=session");
      const user = await profile.json() as { timeZone: string };
      const result = await fetch(`${api}/api/v1/users/me/preferences`, { method: "PUT", headers: { ...headers, "Content-Type": "application/json" }, body: JSON.stringify({ language, timeZone: user.timeZone }), cache: "no-store" });
      if (!result.ok) redirect("/?error=session");
    } catch (error) { if (error && typeof error === "object" && "digest" in error) throw error; redirect("/?error=service"); }
  }
  store.set("tradecore-language", language, { ...cookieOptions, sameSite: "lax", maxAge: 31536000 });
  revalidatePath("/", "layout");
}
export async function authenticate(formData: FormData) {
  const mode = formData.get("mode");
  if (mode !== "login" && mode !== "register") return;
  const email = formData.get("email"); const password = formData.get("password");
  if (typeof email !== "string" || typeof password !== "string") return;
  let ok = false;
  try {
    const response = await fetch(`${api}/api/v1/auth/${mode}`, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ email, password }), cache: "no-store" });
    ok = response.ok && (mode === "register" || await storeSession(response));
    if (ok && mode === "login") {
      const store = await cookies();
      const profile = await fetch(`${api}/api/v1/users/me`, { headers: { Authorization: `Bearer ${store.get("tradecore-session")?.value}` }, cache: "no-store" });
      if (profile.ok) { const user = await profile.json() as { language: string }; if (user.language === "fa-IR" || user.language === "en-US") store.set("tradecore-language", user.language, { ...cookieOptions, sameSite: "lax", maxAge: 31536000 }); else ok = false; } else ok = false;
    }
  } catch { ok = false; }
  if (!ok && mode === "login") { const store = await cookies(); store.delete("tradecore-session"); store.delete("tradecore-refresh"); }
  redirect(ok ? (mode === "register" ? "/?notice=registered" : "/") : "/?error=auth");
}
export async function logout() {
  const store = await cookies(); const refresh = store.get("tradecore-refresh")?.value;
  if (refresh) {
    try { const result = await fetch(`${api}/api/v1/auth/logout`, { method: "POST", headers: { Cookie: `tradecore_refresh=${encodeURIComponent(refresh)}` }, cache: "no-store" }); if (!result.ok) redirect("/?error=session"); }
    catch (error) { if (error && typeof error === "object" && "digest" in error) throw error; redirect("/?error=service"); }
  }
  store.delete("tradecore-session"); store.delete("tradecore-refresh"); redirect("/");
}


