// 記事の構成の規則（docs/rules/article/structures.md の「共通の約束」と guidelines.md §8.2・§9）のうち、
// 機械的に判定できるものを調べる。独立レビューのレビュアーが回ごとに数え直して判定が揺れていたものを、
// ここで決まった判定にする。
//
// 対象の記事: _articles_ja / _articles_en の記事のうち、`## 検証した環境`（英語版は `## Environment tested`）を
// 持つもの（見出しを新しい規則で書いた記事）と、date が NEW_RULE_DATE 以降のもの（新しい規則で書くべき記事）。
// 見出しを書き換えていない既存の記事は対象にしない（structures.md の規則の範囲と同じ）。
// --base を渡したときは、その基準から `##` の見出しの行を消した記事（改名・削除・並べ替え）も対象にする。
// 名前を変えた記事は変更後のパスで対象にし、変更前のコードブロックの中で消した `## ` の行は数えない。
// 節を足すだけの記事は対象にしない。見出しの誤字の訂正は機械では見分けられないので、対象になる。
//
// 調べること:
//   - 汎用の見出し（概要・前提・対象環境・注意点・まとめ、英語版の Overview など）が無いこと
//   - `検証した環境` の節があり、その後ろの `##` が `関連記事` だけであること
//   - `検証した環境` の箇条の項目名が template-ja.md / template-en.md と §12.2 の名前であること（検証環境と計測の方法は必須）
//     英語版の `追検証` は、既存の英語の記事に合わせて `Also tested on` とする。
//   - 各 `##` の直前の行が `---` であること
//   - 導入文（front matter の後、最初の `---` か `##` まで）が 2〜5 文であること
//   - excerpt が日本語 120〜140 字、英語 120〜160 字であること
//   - --base を渡したときだけ: その基準から追加・変更した行が 1 行 1 文であること（§9）と、行末に空白が無いこと
//     （行末の空白はこのスクリプト独自の判定。markdownlint の MD009 の既定より厳しい）
//     既存の行には 1 行に複数の文がある記事が残っているため、変えた行だけを見る。
//
// 使い方:
//   node .github/scripts/check-article-structure.mjs                         # 対象の記事すべて（§9 は見ない）
//   node .github/scripts/check-article-structure.mjs --base origin/main      # あわせて、基準から変えた行の §9（未コミット・未追跡を含む）と、見出しを書き換えた既存の記事
//   node .github/scripts/check-article-structure.mjs _articles_ja/a.md ...   # 指定した記事だけ（対象の判定は同じ）
//   node --test .github/scripts/check-article-structure.test.mjs             # 判定のテスト
//
// 前提とする書き方: front matter は 1 行に 1 つの `key: value`（複数行の値は扱わない）、
// コードブロックはフェンス（リストの中の字下げは数えない）、記事の場所は _articles_ja / _articles_en の直下。
// Markdown・YAML の完全な解析はせず、このリポジトリの記事の書き方で判定が変わる範囲だけを扱う。
//
// 違反が 1 件でもあれば終了コード 1 を返す。外部パッケージは使わない。

import { execFileSync } from "node:child_process";
import { readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

export const NEW_RULE_DATE = "2026-12-06";

const LANG = {
  ja: {
    dir: "_articles_ja",
    env: "検証した環境",
    related: ["関連記事"],
    generic: ["概要", "前提・対象環境", "注意点", "まとめ"],
    labels: ["検証環境", "追検証", "対象コントロール・機能", "アーキテクチャ", "計測の方法"],
    required: ["検証環境", "計測の方法"],
    excerpt: [120, 140],
  },
  en: {
    dir: "_articles_en",
    env: "Environment tested",
    related: ["Related Articles", "Related articles"],
    generic: [
      "Overview",
      "Prerequisites / Environment",
      "Prerequisites and Environment",
      "Notes",
      "Notes and Limitations",
      "Caveats",
      "Summary",
      "Conclusion",
    ],
    labels: ["Tested on", "Also tested on", "Target control / feature", "Architecture", "How it was measured"],
    required: ["Tested on", "How it was measured"],
    excerpt: [120, 160],
  },
};

// 英語の文末の判定で、文の区切りと見なさない略語。etc. は文末にも来るので、次の文の頭が続かないときだけ区切りと見なさない。
const EN_ABBREVIATIONS = ["e.g.", "i.e.", "vs.", "Fig.", "No.", "approx."];
// 英語の次の文の頭。強調・括弧・引用符の記号を飛ばした先が、大文字・数字・インラインコード・.NET であること。
// 一覧に無い略語（approx. 以外の単位の略記など）の後ろに次の文の頭が続く書き方は、区切りと数える（このスクリプトでは見分けない）。
// 小文字で始まる次の文（iOS など）は、文の途中と見分けられないので数えない。
const EN_SENTENCE_START = String.raw`(?:[*_(\[“"]*(?:[A-Z0-9\x60]|\.NET\b))`;

// `## ` の見出しの行なら見出しの名前を返す（閉じの # は除く）。見出しでなければ null。
export function headingText(line) {
  const m = line.match(/^## (.+?)\s*$/);
  if (!m) return null;
  return m[1].replace(/\s+#+$/, "");
}

export function langOf(path) {
  if (path.replace(/\\/g, "/").includes("_articles_en/")) return "en";
  return "ja";
}

// front matter と本文に分ける。行番号は 1 から数えたファイル上の番号を保つ。
export function parse(text) {
  const lines = text.replace(/\r\n/g, "\n").split("\n");
  const fm = {};
  let bodyStart = 0;
  if (lines[0] === "---") {
    const end = lines.indexOf("---", 1);
    for (let i = 1; i < end; i++) {
      const m = lines[i].match(/^([A-Za-z_]+):\s*(.*)$/);
      if (!m) continue;
      const v = m[2];
      // YAML の引用符を外して値に戻す（二重引用符は \" と \\ を、単一引用符は '' をほどく）。
      if (/^".*"$/.test(v)) fm[m[1]] = v.slice(1, -1).replace(/\\(["\\])/g, "$1");
      else if (/^'.*'$/.test(v)) fm[m[1]] = v.slice(1, -1).replace(/''/g, "'");
      else fm[m[1]] = v;
    }
    bodyStart = end + 1;
  }
  // コードブロックの中の行に印を付ける（中の `##` や `---` を見出し・区切りと取り違えないため）。
  const inCode = new Array(lines.length).fill(false);
  let fence = null;
  // HTML コメントの中の行も同じ印を付ける（kramdown はコメントの中の Markdown を見出しにしない）。
  let inComment = false;
  for (let i = bodyStart; i < lines.length; i++) {
    if (!fence && (inComment || /^ {0,3}<!--/.test(lines[i]))) {
      inCode[i] = true;
      const from = inComment ? 0 : lines[i].indexOf("<!--") + 4;
      inComment = !lines[i].slice(from).includes("-->");
      continue;
    }
    const m = lines[i].match(/^ {0,3}(`{3,}|~{3,})/);
    if (fence) {
      inCode[i] = true;
      // 閉じフェンスの後ろに置けるのは空白だけ（CommonMark）。
      const rest = m ? lines[i].slice(lines[i].indexOf(m[1]) + m[1].length) : "";
      if (m && m[1][0] === fence[0] && m[1].length >= fence.length && rest.trim() === "") fence = null;
    } else if (m && !(m[1][0] === "`" && lines[i].slice(lines[i].indexOf(m[1]) + m[1].length).includes("`"))) {
      // バッククォートのフェンスの info string にはバッククォートを置けない（CommonMark）。置いてある行はインラインコード。
      inCode[i] = true;
      fence = m[1];
    }
  }
  return { lines, fm, bodyStart, inCode };
}

// インラインコードを空にする。開きと同じ長さのバッククォートの列で閉じる（CommonMark の code span）。
function stripInlineCode(line) {
  return line.replace(/(?<!`)(`+)(?!`)[\s\S]*?(?<!`)\1(?!`)/g, "``");
}

// 1 行の中の文の数。日本語は句点、英語は終止符の後に空白と次の文の頭が続く箇所で数える。
export function countSentences(line, lang) {
  const s = stripInlineCode(line).trim();
  if (s === "") return 0;
  if (lang === "ja") {
    const n = (s.match(/[。！？](?!」|』|）)/g) || []).length;
    return Math.max(n, 1);
  }
  let t = s;
  for (const a of EN_ABBREVIATIONS) t = t.split(a).join(a.replace(/\./g, ""));
  t = t.replace(new RegExp(String.raw`\betc\.(?!\s+${EN_SENTENCE_START})`, "g"), "etc");
  const n = (t.match(new RegExp(String.raw`[.!?][*_)"”]*\s+(?=${EN_SENTENCE_START})`, "g")) || []).length;
  return n + 1;
}

// headingTouched: その PR で `##` の見出しの行を消した記事（見出しを書き換えた既存の記事。structures.md）。
export function isTarget(text, path, headingTouched = false) {
  if (headingTouched) return true;
  const lang = langOf(path);
  const { lines, fm, inCode } = parse(text);
  const hasEnv = lines.some((l, i) => !inCode[i] && headingText(l) === LANG[lang].env);
  const date = (fm.date || "").slice(0, 10);
  return hasEnv || (date !== "" && date >= NEW_RULE_DATE);
}

// 記事 1 本を調べ、違反の一覧（{ line, message }）を返す。changedLines を渡すと §9 も調べる。
export function checkArticle(text, path, changedLines = null) {
  const lang = langOf(path);
  const L = LANG[lang];
  const { lines, fm, bodyStart, inCode } = parse(text);
  const errors = [];
  const add = (line, message) => errors.push({ line, message });

  const headings = [];
  for (let i = bodyStart; i < lines.length; i++) {
    if (inCode[i]) continue;
    const text = headingText(lines[i]);
    if (text !== null) headings.push({ index: i, text });
  }

  for (const h of headings) {
    if (L.generic.includes(h.text)) add(h.index + 1, `汎用の見出し「${h.text}」を使っている`);
    let p = h.index - 1;
    while (p >= bodyStart && lines[p].trim() === "") p--;
    if (p >= bodyStart && lines[p].trim() !== "---") add(h.index + 1, `見出し「${h.text}」の前に --- が無い`);
  }

  const envPos = headings.findIndex((h) => h.text === L.env);
  if (envPos < 0) {
    add(0, `「## ${L.env}」の節が無い`);
  } else {
    for (const h of headings.slice(envPos + 1)) {
      if (!L.related.includes(h.text)) add(h.index + 1, `「## ${L.env}」の後ろに「${h.text}」がある（後ろに置けるのは関連記事だけ）`);
    }
    const start = headings[envPos].index + 1;
    // 節の終わりは次の `---`（その後ろの関連記事の一覧を項目と取り違えないため）。
    let end = envPos + 1 < headings.length ? headings[envPos + 1].index : lines.length;
    for (let i = start; i < end; i++) {
      if (!inCode[i] && lines[i].trim() === "---") {
        end = i;
        break;
      }
    }
    const found = new Set();
    for (let i = start; i < end; i++) {
      if (inCode[i]) continue;
      const m = lines[i].match(/^- ([^:：]+?)[:：]/);
      if (!m) continue;
      const label = m[1].trim();
      found.add(label);
      if (!L.labels.includes(label)) add(i + 1, `「## ${L.env}」の項目名「${label}」がテンプレートに無い（${L.labels.join(" / ")}）`);
    }
    for (const r of L.required) {
      if (!found.has(r)) add(headings[envPos].index + 1, `「## ${L.env}」に必須の項目「${r}」が無い`);
    }
  }

  // 導入文: front matter の後、最初の --- か ## までの、空でない行（表・図・HTML は数えない）。
  let introSentences = 0;
  for (let i = bodyStart; i < lines.length; i++) {
    const t = lines[i].trim();
    if (!inCode[i] && (t === "---" || t.startsWith("## "))) break;
    if (inCode[i] || t === "" || t.startsWith("|") || t.startsWith("<") || t.startsWith("{%") || /^!\[[^\]]*\]\([^)]*\)$/.test(t)) continue;
    introSentences += countSentences(t, lang);
  }
  if (introSentences < 2 || introSentences > 5) add(bodyStart + 1, `導入文が ${introSentences} 文（2〜5 文にする）`);

  const excerptLength = [...(fm.excerpt || "")].length;
  const [min, max] = L.excerpt;
  if (excerptLength < min || excerptLength > max) add(0, `excerpt が ${excerptLength} 字（${min}〜${max} 字にする）`);

  if (changedLines) {
    for (const n of changedLines) {
      const i = n - 1;
      if (i < bodyStart || i >= lines.length || inCode[i]) continue;
      const raw = lines[i];
      if (/[ \t]+$/.test(raw)) add(n, "行末に空白がある");
      const t = raw.trim();
      if (t === "" || t.startsWith("|") || t.startsWith("<") || t.startsWith("#") || t.startsWith("{")) continue;
      const k = countSentences(t.replace(/^(- |\d+\. )/, ""), lang);
      if (k > 1) add(n, `1 行に ${k} 文ある（§9: 文末で改行する）`);
    }
  }
  return errors;
}

// git diff から、ファイルごとに追加・変更した行の番号を集める。
// `##` の見出しの行を消したファイルは result.headings に入れる（足しただけのファイルは入れない）。
// isOldCode(oldPath, oldLine) が true を返す消した行（変更前の記事のコードブロックの中の行）は、見出しとみなさない。
export function changedLinesFromDiff(diff, isOldCode = () => false) {
  const result = new Map();
  result.headings = new Set();
  let oldFile = null;
  let file = null;
  let next = 0;
  let oldNext = 0;
  // `--- `・`+++ ` をファイルの見出しとして読むのは、`diff --git` の行から最初の `@@` までだけ
  // （記事の中の `-- ` や `++ ` で始まる行を消した・足した diff の行と取り違えないため）。
  let inHeader = false;
  for (const line of diff.split("\n")) {
    if (line.startsWith("diff --git ")) {
      inHeader = true;
      continue;
    }
    if (inHeader && line.startsWith("--- ")) {
      oldFile = line.startsWith("--- a/") ? line.slice(6).trim() : null;
      continue;
    }
    if (inHeader && line.startsWith("+++ ")) {
      file = line.startsWith("+++ b/") ? line.slice(6).trim() : null;
      if (file && !result.has(file)) result.set(file, []);
      continue;
    }
    const h = line.match(/^@@ -(\d+)(?:,\d+)? \+(\d+)(?:,\d+)? @@/);
    if (h) {
      inHeader = false;
      oldNext = Number(h[1]);
      next = Number(h[2]);
      continue;
    }
    if (!file) continue;
    // 名前を変えた記事でも、変更後のパスで記録する（対象の判定は変更後のパスで引くため）。
    if (line.startsWith("-## ") && !isOldCode(oldFile ?? file, oldNext)) result.headings.add(file);
    if (line.startsWith("+")) result.get(file).push(next++);
    else if (line.startsWith("-")) oldNext++;
    else if (!line.startsWith("\\")) {
      next++;
      oldNext++;
    }
  }
  return result;
}

function listArticles() {
  return ["_articles_ja", "_articles_en"].flatMap((d) =>
    readdirSync(d)
      .filter((f) => f.endsWith(".md"))
      .map((f) => join(d, f).replace(/\\/g, "/")),
  );
}

function main(argv) {
  let base = null;
  const files = [];
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === "--base") base = argv[++i];
    else files.push(argv[i]);
  }
  const targets = (files.length > 0 ? files : listArticles()).map((f) => f.replace(/\\/g, "/"));

  let changed = new Map();
  if (base) {
    // 未コミットの変更も含めるため、基準との merge base と作業ツリーを比べる。未追跡の記事は全行を変えた行とみなす
    // （対象かどうかは、ほかの記事と同じく日付と検証した環境の見出しで決める）。
    // core.quotePath=false で、日本語などのパスを引用符で囲まずに出させる（diff の見出しと ls-files の名前をそのまま読むため）。
    const git = (args) =>
      execFileSync("git", ["-c", "core.quotePath=false", ...args], { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 });
    const mergeBase = git(["merge-base", base, "HEAD"]).trim();
    const oldCode = new Map();
    const isOldCode = (oldPath, oldLine) => {
      if (!oldCode.has(oldPath)) oldCode.set(oldPath, parse(git(["show", `${mergeBase}:${oldPath}`])).inCode);
      return oldCode.get(oldPath)[oldLine - 1] === true;
    };
    changed = changedLinesFromDiff(git(["diff", "--no-ext-diff", "--no-color", "--src-prefix=a/", "--dst-prefix=b/", "--ignore-cr-at-eol", "-U0", mergeBase, "--", "_articles_ja", "_articles_en"]), isOldCode);
    for (const f of git(["ls-files", "--others", "--exclude-standard", "--", "_articles_ja", "_articles_en"]).split("\n")) {
      if (!f.endsWith(".md")) continue;
      const n = readFileSync(f, "utf8").split("\n").length;
      changed.set(f, Array.from({ length: n }, (_, i) => i + 1));
    }
  }

  let count = 0;
  let checked = 0;
  for (const path of targets) {
    const text = readFileSync(path, "utf8");
    if (!isTarget(text, path, base ? changed.headings.has(path) : false)) continue;
    checked++;
    const errors = checkArticle(text, path, base ? changed.get(path) || [] : null);
    for (const e of errors) {
      console.log(`${path}:${e.line}: ${e.message}`);
      count++;
    }
  }
  console.log(`${checked} 本を調べ、違反は ${count} 件。`);
  return count === 0 ? 0 : 1;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  process.exitCode = main(process.argv.slice(2));
}
