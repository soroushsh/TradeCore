import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";

test("English and Persian provide the same nonempty translation keys", async () => {
  const en = JSON.parse(await readFile(new URL("../messages/en-US.json", import.meta.url), "utf8"));
  const fa = JSON.parse(await readFile(new URL("../messages/fa-IR.json", import.meta.url), "utf8"));
  assert.deepEqual(Object.keys(en.Home).sort(), Object.keys(fa.Home).sort());
  for (const locale of [en, fa]) for (const value of Object.values(locale.Home)) assert.ok(typeof value === "string" && value.trim());
  assert.notEqual(en.Home.login, fa.Home.login);
});
