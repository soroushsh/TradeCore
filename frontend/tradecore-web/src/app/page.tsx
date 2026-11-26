import Link from "next/link";
import { cookies } from "next/headers";
import { getTranslations } from "next-intl/server";
import { authenticate, changeLanguage, logout } from "./actions";

export default async function Home({ searchParams }: PageProps<"/">) {
  const t = await getTranslations("Home");
  const params = await searchParams;
  const authenticated = (await cookies()).has("tradecore-refresh");
  const error = params.error === "auth" ? t("authError") : params.error === "session" ? t("sessionError") : params.error === "service" ? t("serviceError") : null;
  return <main className="mx-auto max-w-4xl p-8">
    <h1 className="text-3xl font-semibold">{t("title")}</h1>
    <p className="mt-4">{t("description")}</p>
    <nav aria-label={t("navigation")} className="mt-6 flex gap-4"><Link href="/">{t("home")}</Link></nav>
    {error && <p role="alert" className="mt-4">{error}</p>}
    {params.notice === "registered" && <p role="status" className="mt-4">{t("registered")}</p>}
    <form action={changeLanguage} className="mt-8 flex items-center gap-3">
      <span>{t("language")}</span>
      <button className="rounded border px-3 py-2" name="language" value="en-US" type="submit">{t("english")}</button>
      <button className="rounded border px-3 py-2" name="language" value="fa-IR" type="submit">{t("persian")}</button>
    </form>
    {authenticated ? <form action={logout} className="mt-8"><button className="rounded border px-3 py-2" type="submit">{t("logout")}</button></form> :
      <form action={authenticate} className="mt-8 flex max-w-sm flex-col gap-3">
        <label htmlFor="email">{t("email")}</label><input className="rounded border p-2" id="email" name="email" type="email" autoComplete="username" required />
        <label htmlFor="password">{t("password")}</label><input className="rounded border p-2" id="password" name="password" type="password" autoComplete="current-password" required />
        <div className="flex gap-3"><button className="rounded border px-3 py-2" name="mode" value="login" type="submit">{t("login")}</button><button className="rounded border px-3 py-2" name="mode" value="register" type="submit">{t("register")}</button></div>
      </form>}
  </main>;
}
