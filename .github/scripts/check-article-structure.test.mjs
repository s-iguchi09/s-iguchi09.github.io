// check-article-structure.mjs の判定のテスト。
//   node --test .github/scripts/check-article-structure.test.mjs

import assert from "node:assert/strict";
import test from "node:test";
import { changedLinesFromDiff, checkArticle, countSentences, isTarget } from "./check-article-structure.mjs";

const JA_EXCERPT = "あ".repeat(130);
const EN_EXCERPT = "a".repeat(140);

function ja(body, excerpt = JA_EXCERPT) {
  return `---\ntitle: "t"\ndate: 2026-12-07\nexcerpt: "${excerpt}"\n---\n${body}`;
}

const GOOD_JA = ja(
  [
    "",
    "一文目である。",
    "二文目である。",
    "",
    "---",
    "",
    "## 原因: 何かが起きる",
    "",
    "本文。",
    "",
    "---",
    "",
    "## 検証した環境",
    "",
    "- 検証環境: .NET 10 / Windows 11",
    "- 計測の方法: シーンで測った。",
    "",
    "---",
    "",
    "<!-- 関連記事 -->",
    "- [記事](/ja/articles/x/)：説明",
    "",
  ].join("\n"),
);

test("規則に合った日本語の記事は違反なし", () => {
  assert.deepEqual(checkArticle(GOOD_JA, "_articles_ja/a.md"), []);
});

test("汎用の見出しを見つける", () => {
  const text = GOOD_JA.replace("## 原因: 何かが起きる", "## まとめ");
  assert.match(checkArticle(text, "_articles_ja/a.md")[0].message, /汎用の見出し/);
  const closed = GOOD_JA.replace("## 原因: 何かが起きる", "## まとめ ##");
  assert.match(checkArticle(closed, "_articles_ja/a.md")[0].message, /汎用の見出し「まとめ」/);
  assert.equal(isTarget(GOOD_JA.replace("## 検証した環境", "## 検証した環境 ##"), "_articles_ja/a.md"), true);
});

test("見出しの前の --- の抜けを見つける", () => {
  const text = GOOD_JA.replace("---\n\n## 原因", "## 原因");
  assert.ok(checkArticle(text, "_articles_ja/a.md").some((e) => /--- が無い/.test(e.message)));
});

test("検証した環境の後ろに関連記事以外の節があると違反", () => {
  const text = GOOD_JA.replace("<!-- 関連記事 -->", "## 補足\n\n本文。");
  assert.ok(checkArticle(text, "_articles_ja/a.md").some((e) => /後ろに「補足」/.test(e.message)));
});

test("検証した環境の項目名と必須の項目", () => {
  const text = GOOD_JA.replace("- 計測の方法: シーンで測った。", "- 測り方: シーンで測った。");
  const messages = checkArticle(text, "_articles_ja/a.md").map((e) => e.message);
  assert.ok(messages.some((m) => /項目名「測り方」/.test(m)));
  assert.ok(messages.some((m) => /必須の項目「計測の方法」/.test(m)));
});

test("導入文の文数", () => {
  const one = GOOD_JA.replace("二文目である。\n", "");
  assert.ok(checkArticle(one, "_articles_ja/a.md").some((e) => /導入文が 1 文/.test(e.message)));
  const six = GOOD_JA.replace("二文目である。", "二。\n三。\n四。\n五。\n六。");
  assert.ok(checkArticle(six, "_articles_ja/a.md").some((e) => /導入文が 6 文/.test(e.message)));
});

test("excerpt の字数", () => {
  const short = ja(GOOD_JA.split("---\n").slice(2).join("---\n"), "あ".repeat(119));
  assert.ok(checkArticle(short, "_articles_ja/a.md").some((e) => /excerpt が 119 字/.test(e.message)));
});

test("変えた行だけ §9 と行末の空白を見る", () => {
  const text = GOOD_JA.replace("本文。", "一つ目。二つ目。  ");
  const line = text.split("\n").findIndex((l) => l.startsWith("一つ目")) + 1;
  assert.deepEqual(checkArticle(text, "_articles_ja/a.md"), []);
  const messages = checkArticle(text, "_articles_ja/a.md", [line]).map((e) => e.message);
  assert.ok(messages.some((m) => /2 文/.test(m)));
  assert.ok(messages.some((m) => /行末に空白/.test(m)));
});

test("英語の文の数え方（略語・コード・.NET を区切りにしない）", () => {
  assert.equal(countSentences("Use `a.B` on .NET 10, e.g. here.", "en"), 1);
  assert.equal(countSentences("First one. Second one.", "en"), 2);
  assert.equal(countSentences("Use this API. .NET 10 supports it.", "en"), 2);
  assert.equal(countSentences('He said, "Done." Next, restart the app.', "en"), 2);
  assert.equal(countSentences("Use Windows, Linux, etc. Restart the app.", "en"), 2);
  assert.equal(countSentences("Use Windows, Linux, etc. and restart.", "en"), 1);
  assert.equal(countSentences("Use the default value. 64 is also supported.", "en"), 2);
  assert.equal(countSentences("The timeout is approx. 5 ms.", "en"), 1);
  assert.equal(countSentences("Use Windows, Linux, etc. **when available**.", "en"), 1);
  assert.equal(countSentences("Use Windows, Linux, etc. **Restart** the app.", "en"), 2);
  assert.equal(countSentences("Done. **Next** step.", "en"), 2);
  assert.equal(countSentences("*First sentence.* Second sentence.", "en"), 2);
  assert.equal(countSentences("``a。b。`` を使う。", "ja"), 1);
  assert.equal(countSentences("Write ``x. Y`` here.", "en"), 1);
  assert.equal(countSentences("一文。**二文目。**", "ja"), 2);
  assert.equal(countSentences("「引用。」と書く。", "ja"), 1);
});

test("英語の記事の見出しと項目名", () => {
  const text = `---\ndate: 2026-12-07\nexcerpt: "${EN_EXCERPT}"\n---\n\nOne.\nTwo.\n\n---\n\n## Summary\n\nx\n\n---\n\n## Environment tested\n\n- Tested on: .NET 10\n- How it was measured: scene\n`;
  const messages = checkArticle(text, "_articles_en/a.md").map((e) => e.message);
  assert.deepEqual(messages, ["汎用の見出し「Summary」を使っている"]);
});

test("対象の判定: 検証した環境があるか、新しい規則の日付以降", () => {
  assert.equal(isTarget(GOOD_JA, "_articles_ja/a.md"), true);
  const old = "---\ndate: 2026-04-20\n---\n\n## 概要\n\nx\n";
  assert.equal(isTarget(old, "_articles_ja/a.md"), false);
  assert.equal(isTarget(old, "_articles_ja/a.md", true), true);
});

test("diff から変えた行の番号を集める", () => {
  const diff = [
    "diff --git a/_articles_ja/a.md b/_articles_ja/a.md",
    "--- a/_articles_ja/a.md",
    "+++ b/_articles_ja/a.md",
    "@@ -3,0 +4,2 @@",
    "+x",
    "+y",
    "@@ -10 +12 @@",
    "-old",
    "+new",
  ].join("\n");
  assert.deepEqual(changedLinesFromDiff(diff).get("_articles_ja/a.md"), [4, 5, 12]);
  assert.equal(changedLinesFromDiff(diff).headings.size, 0);
  const renamed = diff.replace("-old\n+new", "-## 概要\n+## 何が起きるか");
  assert.ok(changedLinesFromDiff(renamed).headings.has("_articles_ja/a.md"));
  const added = diff.replace("-old\n+new", "+## 補足");
  assert.equal(changedLinesFromDiff(added).headings.size, 0);
  // 変更前のコードブロックの中の `## ` を消しただけなら、見出しの書き換えではない（変更前の 10 行目）。
  assert.equal(changedLinesFromDiff(renamed, (_, line) => line === 10).headings.size, 0);
  assert.equal(changedLinesFromDiff(renamed, (_, line) => line === 11).headings.size, 1);
  // 名前を変えた記事は変更後のパスで記録する。
  const moved = renamed.replace("--- a/_articles_ja/a.md", "--- a/_articles_ja/old.md");
  assert.ok(changedLinesFromDiff(moved).headings.has("_articles_ja/a.md"));
  // 記事の中の `-- `・`++ ` で始まる行を消した・足した diff の行を、ファイルの見出しと取り違えない。
  const dashes = diff.replace("-old\n+new", "--- dashes\n-## 概要\n+++ plus");
  const r = changedLinesFromDiff(dashes, (_, line) => line === 10);
  assert.deepEqual(r.get("_articles_ja/a.md"), [4, 5, 12]);
  assert.equal(r.headings.size, 1);
});

test("excerpt の \\\" は 1 字と数える", () => {
  const text = ja(GOOD_JA.split("---\n").slice(2).join("---\n"), "あ".repeat(139) + '\\"');
  assert.ok(!checkArticle(text, "_articles_ja/a.md").some((e) => /excerpt/.test(e.message)));
});

test("excerpt と date の単一引用符を外す", () => {
  const body = GOOD_JA.split("---\n").slice(2).join("---\n");
  const text = `---\ntitle: "t"\ndate: '2026-12-07'\nexcerpt: '${"あ".repeat(140)}'\n---\n${body}`;
  assert.deepEqual(checkArticle(text, "_articles_ja/a.md"), []);
  const old = "---\ndate: '2026-12-07'\n---\n\n## 概要\n\nx\n";
  assert.equal(isTarget(old, "_articles_ja/a.md"), true);
});

test("excerpt の \\\\ は 1 字と数える", () => {
  const text = ja(GOOD_JA.split("---\n").slice(2).join("---\n"), "あ".repeat(139) + "\\\\");
  assert.ok(!checkArticle(text, "_articles_ja/a.md").some((e) => /excerpt/.test(e.message)));
});

test("画像だけの行は導入文の文数に入れない", () => {
  const text = GOOD_JA.replace("二文目である。\n", "二。\n三。\n四。\n五。\n![図](figure.png)\n");
  assert.ok(!checkArticle(text, "_articles_ja/a.md").some((e) => /導入文/.test(e.message)));
});

test("HTML コメントの中の見出しを見出しとみなさない", () => {
  const old = "---\ndate: 2026-04-20\n---\n\n<!--\n## 検証した環境\n-->\n\n## 概要\n\nx\n";
  assert.equal(isTarget(old, "_articles_ja/a.md"), false);
  const text = GOOD_JA.replace("本文。", "<!-- メモ\n## まとめ\n-->");
  assert.deepEqual(checkArticle(text, "_articles_ja/a.md"), []);
  // 4 個以上の字下げはコードブロックなので、コメントの開きとみなさない。
  const indented = GOOD_JA.replace("本文。", "    <!--\n\n## まとめ");
  assert.ok(checkArticle(indented, "_articles_ja/a.md").some((e) => /汎用の見出し「まとめ」/.test(e.message)));
});

test("行頭のインラインコードをフェンスと取り違えない", () => {
  const text = GOOD_JA.replace("本文。", "```literal``` を使う。");
  assert.deepEqual(checkArticle(text, "_articles_ja/a.md"), []);
});

test("閉じフェンスの後ろに文字がある行ではコードブロックを閉じない", () => {
  const text = GOOD_JA.replace("本文。", "```text\n```text\n## まとめ\n```");
  assert.deepEqual(checkArticle(text, "_articles_ja/a.md"), []);
});
