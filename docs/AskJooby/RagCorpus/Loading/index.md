---
layout: default
title: RAG Corpus Ask Jooby While Loading
nav_order: 6
parent: RAG Corpus
grand_parent: Ask Jooby
---

# Ask Jooby While the Corpus Is Loading

While the corpus is not yet in step, a documentation search is incomplete, and Ask Jooby should say so instead of
concluding that the documentation has nothing on the subject. In that state the result of the search carries a sentence
telling Ask Jooby that the Pasture is still being loaded and that it should tell you so in its own words, typically that
it cannot "chew the cud properly yet". It appears in your language.

| State of the corpus | What Ask Jooby is told                       |
|---------------------|----------------------------------------------|
| Nothing loaded yet  | The Pasture is still being loaded.           |
| Loading             | The same, with how many Bites are in so far. |
| Loaded              | Nothing is added.                            |

Search still finds a chunk without a vector by its text. The vectors come with the corpus, embedded at build time, so
nothing is in progress once the corpus is loaded.

The sentence follows the latest run of the task, including a re-sync of a changed corpus on one node, which shows it on
every node until it has finished. Where the task is switched off on every node and the table is empty, the sentence
stays until some node with `EnableAskJooby` and `EnableRagCorpusSync` on has loaded the corpus. The state is read at
most every 30 seconds, and a failure to read it never fails or slows a search.
