---
# This file is the skeleton for structure type 1, "diagnostic / single cause". See structures.md for the list of types.
# Do not copy these two lines into an article.
layout: article-en
title: "(Title)"
# タイトルが 59 字を超える場合のみ、次の行のコメントを外して 59 字以内の短縮版を書く（guidelines.md §8.1）。
# seo_title: "(Shortened title for search results)"
date: YYYY-MM-DD
category: (Category)
excerpt: "(Article summary. 120-160 characters.)"
# 代表となるスクリーンショットがある場合のみ、次の行のコメントを外して設定する（SVG は指定しない）。
# image: /images/articles/(slug)/(file).png
---

[Introduction. Place it at the top of the body without a heading (see the shared rules in structures.md). In 2–5 sentences, state what happens, the gist of the conclusion, and the supported range (e.g., WPF on .NET 6 or later).]

---

## Problem

[Describe the situation and what issue occurs.]

[画面に現れる問題であれば、実際に動かしたスクリーンショットを添える。日本語版と同じ画像を使い、alt と figcaption のみ英語で書く。前後に空行を置くこと。詳細は `guidelines.md` §11。]

<figure class="article-figure">
  <img src="/images/articles/(slug)/(file).png" alt="(Alternative text describing the image content.)" width="(actual)" height="(actual)" loading="lazy">
  <figcaption>(What the figure shows, including the environment it was produced on.)</figcaption>
</figure>

---

## Cause / Background

[Explain why the problem occurs.]

---

## Solution

[Summarize the approach taken.]

---

## Implementation

[Describe what the following code does and why this approach is used before the code block. Set the fenced code block language to match the language used in the article.]

```(language)
// Code sample
```

[After the code, describe constraints, important behavior, or expected output.]

---

## (A heading that states the pitfall, e.g., Closing during the check loses the save)

[The constraint or pitfall, and the implementation pattern to avoid. Do not use a generic heading such as "Notes", "Caveats" or "Notes and Limitations". Split into several sections if there are several pitfalls.]

---

## Alternatives / Comparison

| Approach | Pros | Cons | Best suited for |
|---|---|---|---|
| (Approach A) | | | |
| (Approach B) | | | |

---

## (A heading that states the conclusion, e.g., Which approach to choose)

[State the final recommendation. Specify which approach to choose and under what conditions. Leave this section out if it would add nothing to the introduction. Do not use a generic heading such as "Summary" or "Conclusion".]

---

## Environment tested

- Tested on: (e.g., .NET 10 / Windows 11)
- Target control / feature: (e.g., WPF DataGrid)
- Architecture: (e.g., MVVM / code-behind)
- How it was measured: (e.g., what the (scene name) scene in tools/screenshot-capture measured)

---

<!-- Related articles -->
<!-- - [Related article title](URL) -->
