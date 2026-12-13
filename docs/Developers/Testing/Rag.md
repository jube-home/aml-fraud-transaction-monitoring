---
layout: default
title: Rag Chunk Extraction
nav_order: 34
parent: Testing
grand_parent: Developers
---

# Rag Chunk Extraction

Tests of the Jube.Rag library, the port of the Chunker that turns the source tree, the documentation and the cluster
material into the chunks Ask Jooby retrieves from. The unit tests need no database and no network. The fidelity tests
read the committed corpus directory and prove that the extraction produces, for the fixture files, the same chunk text
and therefore the same content hash, because existing embeddings are reused by that hash.

### ChunkCategoryTests

`Jube.Test.Rag.ChunkCategoryTests` — 3 tests. Category: Unit.

| Test                                     | Kind | Verifies                                      |
|------------------------------------------|------|-----------------------------------------------|
| `CodeSourceTypeInfersTheCodeCategory`    | Fact | Code source type infers the code category.    |
| `DocSourceTypeInfersTheDocumentCategory` | Fact | Doc source type infers the document category. |
| `AnyOtherSourceTypeFallsBackToDocument`  | Fact | Any other source type falls back to document. |

### ChunkDeduplicatorTests

`Jube.Test.Rag.ChunkDeduplicatorTests` — 2 tests. Category: Unit.

| Test                                              | Kind | Verifies                                                    |
|---------------------------------------------------|------|-------------------------------------------------------------|
| `TwoChunksWithOneHashKeepTheFirstInTheOrderGiven` | Fact | Two chunks with one hash keep the first in the order given. |
| `ChunksWithDistinctHashesAreAllKeptInTheirOrder`  | Fact | Chunks with distinct hashes are all kept in their order.    |

### ChunkExtractorTests

`Jube.Test.Rag.ChunkExtractorTests` — 6 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                  |
|------------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `CodeDocumentsAndInfrastructureFilesAreRoutedToTheirOwnChunkers` | Fact | Code documents and infrastructure files are routed to their own chunkers. |
| `OnlyFilesUnderTheClusterRootCarryTheReferenceClusterCaveat`     | Fact | Only files under the cluster root carry the reference cluster caveat.     |
| `RelativePathsUseForwardSlashesAndNeverTheRootDirectory`         | Fact | Relative paths use forward slashes and never the root directory.          |
| `ANulByteIsReplacedBeforeChunkingAndReported`                    | Fact | A nul byte is replaced before chunking and reported.                      |
| `ExtractingTheSameTreeTwiceGivesTheSameChunksInTheSameOrder`     | Fact | Extracting the same tree twice gives the same chunks in the same order.   |
| `ACancelledTokenStopsTheExtraction`                              | Fact | A cancelled token stops the extraction.                                   |

### ChunkPipelineTests

`Jube.Test.Rag.ChunkPipelineTests` — 4 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                     |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------------|
| `TwoIdenticalSectionsOfOnePageKeepTheFirstAndReportTheDuplicate`   | Fact | Two identical sections of one page keep the first and report the duplicate.  |
| `RunningThePipelineTwiceGivesTheSameHashesInTheSameOrder`          | Fact | Running the pipeline twice gives the same hashes in the same order.          |
| `AnOversizedMatchTargetIsDemotedAndItsContinuationPartsAreCounted` | Fact | An oversized match target is demoted and its continuation parts are counted. |
| `AdditionalChunksJoinTheCorpusAfterTheExtractedOnes`               | Fact | Additional chunks join the corpus after the extracted ones.                  |

### ChunkRendererTests

`Jube.Test.Rag.ChunkRendererTests` — 9 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                             |
|---------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `RenderIsStableAcrossDifferentStartAndEndLines`                           | Fact | Render is stable across different start and end lines.                               |
| `RenderIsStableAcrossDifferentParentHashes`                               | Fact | Render is stable across different parent hashes.                                     |
| `RenderDoesNotContainALineRangeAtAll`                                     | Fact | Render does not contain a line range at all.                                         |
| `RenderChangesWhenTheQualifiedNameChanges`                                | Fact | Render changes when the qualified name changes.                                      |
| `RenderChangesWhenTheSourceTextChanges`                                   | Fact | Render changes when the source text changes.                                         |
| `RenderIncludesTheQualifiedNameAsTheHeading`                              | Fact | Render includes the qualified name as the heading.                                   |
| `RenderWidensTheCodeFenceWhenSourceTextContainsBackticks`                 | Fact | Render widens the code fence when source text contains backticks.                    |
| `RenderOmitsTheNamespaceLineWhenNamespaceIsEmpty`                         | Fact | Render omits the namespace line when namespace is empty.                             |
| `RenderUsesContentsHeadingForFileChunksAndSourceHeadingForEverythingElse` | Fact | Render uses contents heading for file chunks and source heading for everything else. |

### ChunkingOptionsTests

`Jube.Test.Rag.ChunkingOptionsTests` — 6 tests. Category: Unit.

| Test                                                           | Kind   | Verifies                                                              |
|----------------------------------------------------------------|--------|-----------------------------------------------------------------------|
| `BuiltInExcludedDirectoriesAreMatchedWithoutRegardToCase`      | Fact   | Built in excluded directories are matched without regard to case.     |
| `IsGeneratedFileRecognizesKnownGeneratedFilePatterns`          | Theory | Is generated file recognizes known generated file patterns.           |
| `IsGeneratedFileIsCaseInsensitive`                             | Fact   | Is generated file is case insensitive.                                |
| `InfrastructurePathsAreTheFilesUnderAnInfrastructureDirectory` | Theory | Infrastructure paths are the files under an infrastructure directory. |
| `LinksCarryTheShippedPublicationBasesByDefault`                | Fact   | Links carry the shipped publication bases by default.                 |
| `ABlankBaseTurnsThatKindOfLinkOff`                             | Fact   | A blank base turns that kind of link off.                             |

### CodeChunkWalkerTests

`Jube.Test.Rag.CodeChunkWalkerTests` — 22 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                |
|-------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------|
| `EmptyFileProducesJustTheFileChunk`                                                       | Fact | Empty file produces just the file chunk.                                                                |
| `FileWithOnlyUsingsProducesJustTheFileChunk`                                              | Fact | File with only usings produces just the file chunk.                                                     |
| `SimpleClassWithOneMethodProducesFileTypeAndMethodWithCorrectParentLinkage`               | Fact | Simple class with one method produces file type and method with correct parent linkage.                 |
| `NestedTypesChainParentHashesThroughEachLevel`                                            | Fact | Nested types chain parent hashes through each level.                                                    |
| `FileScopedNamespaceIsHandledTheSameAsBlockScoped`                                        | Fact | File scoped namespace is handled the same as block scoped.                                              |
| `LocalFunctionsAndLambdasStayEmbeddedInTheirParentMethodRatherThanBecomingTheirOwnChunks` | Fact | Local functions and lambdas stay embedded in their parent method rather than becoming their own chunks. |
| `FieldsDoNotBecomeTheirOwnChunksButAppearInTheTypesMemberList`                            | Fact | Fields do not become their own chunks but appear in the types member list.                              |
| `AutoPropertyBecomesOneChunkForTheWholeDeclaration`                                       | Fact | Auto property becomes one chunk for the whole declaration.                                              |
| `PropertyWithRealAccessorLogicSplitsOnePerImplementedAccessor`                            | Fact | Property with real accessor logic splits one per implemented accessor.                                  |
| `PropertyWithOnlyAGetterAndARealSetterSplitsBothAccessorsNotJustTheImplementedOne`        | Fact | Property with only a getter and a real setter splits both accessors not just the implemented one.       |
| `InterfaceOnlyPropertyContractBecomesOneChunkNotSplitIntoAccessors`                       | Fact | Interface only property contract becomes one chunk not split into accessors.                            |
| `IndexerFollowsTheSameSplitRuleAsProperties`                                              | Fact | Indexer follows the same split rule as properties.                                                      |
| `FieldStyleEventProducesOneChunkPerDeclaredName`                                          | Fact | Field style event produces one chunk per declared name.                                                 |
| `AccessorStyleEventWithRealLogicSplitsIntoAddAndRemove`                                   | Fact | Accessor style event with real logic splits into add and remove.                                        |
| `ConstructorAndDestructorAreCapturedAsDistinctKinds`                                      | Fact | Constructor and destructor are captured as distinct kinds.                                              |
| `OperatorOverloadsAndConversionOperatorsAreCaptured`                                      | Fact | Operator overloads and conversion operators are captured.                                               |
| `ExplicitInterfaceImplementationIncludesTheInterfaceNameInTheMember`                      | Fact | Explicit interface implementation includes the interface name in the member.                            |
| `RecordAndRecordStructAreDistinguished`                                                   | Fact | Record and record struct are distinguished.                                                             |
| `EnumDoesNotDescendIntoItsValuesAsSeparateChunks`                                         | Fact | Enum does not descend into its values as separate chunks.                                               |
| `GenericMethodIncludesTypeParametersInItsName`                                            | Fact | Generic method includes type parameters in its name.                                                    |
| `TopLevelTypesAreListedInTheFileChunksSummary`                                            | Fact | Top level types are listed in the file chunks summary.                                                  |
| `MalformedSourceDoesNotThrowAndStillProducesAFileChunk`                                   | Fact | Malformed source does not throw and still produces a file chunk.                                        |

### DocChunkRendererTests

`Jube.Test.Rag.DocChunkRendererTests` — 7 tests. Category: Unit.

| Test                                                 | Kind | Verifies                                                     |
|------------------------------------------------------|------|--------------------------------------------------------------|
| `RenderIsStableAcrossDifferentStartAndEndLines`      | Fact | Render is stable across different start and end lines.       |
| `RenderIsStableAcrossDifferentParentHashes`          | Fact | Render is stable across different parent hashes.             |
| `RenderDoesNotContainALineRangeAtAll`                | Fact | Render does not contain a line range at all.                 |
| `RenderIncludesTheBreadcrumbAndNameAsTheHeading`     | Fact | Render includes the breadcrumb and name as the heading.      |
| `RenderFallsBackToJustTheNameWhenBreadcrumbIsEmpty`  | Fact | Render falls back to just the name when breadcrumb is empty. |
| `RenderChangesWhenTheBodyChanges`                    | Fact | Render changes when the body changes.                        |
| `RenderTrimsLeadingAndTrailingWhitespaceFromTheBody` | Fact | Render trims leading and trailing whitespace from the body.  |

### DocCommentFormatterTests

`Jube.Test.Rag.DocCommentFormatterTests` — 12 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                    |
|-------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `MethodWithNoDocCommentReturnsNull`                               | Fact | Method with no doc comment returns null.                                    |
| `SimpleSummaryIsExtracted`                                        | Fact | Simple summary is extracted.                                                |
| `MultiLineSummaryIsJoinedIntoOneLine`                             | Fact | Multi line summary is joined into one line.                                 |
| `ParamTagsAreExtractedWithTheirName`                              | Fact | Param tags are extracted with their name.                                   |
| `TypeParamTagsAreExtractedWithTheirName`                          | Fact | Type param tags are extracted with their name.                              |
| `ReturnsTagIsExtracted`                                           | Fact | Returns tag is extracted.                                                   |
| `ExceptionTagIsExtractedWithItsCref`                              | Fact | Exception tag is extracted with its cref.                                   |
| `SeeCrefInsideTextIsInlinedRatherThanLeftAsARawTag`               | Fact | See cref inside text is inlined rather than left as a raw tag.              |
| `HtmlEntitiesAreDecoded`                                          | Fact | Html entities are decoded.                                                  |
| `JavadocStyleBlockCommentsAreHandled`                             | Fact | Javadoc style block comments are handled.                                   |
| `EmptyDocCommentReturnsNull`                                      | Fact | Empty doc comment returns null.                                             |
| `UnrecognizedContentFallsBackToCleanedRawTextInsteadOfDroppingIt` | Fact | Unrecognized content falls back to cleaned raw text instead of dropping it. |

### HashingTests

`Jube.Test.Rag.HashingTests` — 5 tests. Category: Unit.

| Test                                      | Kind | Verifies                                     |
|-------------------------------------------|------|----------------------------------------------|
| `SameContentAlwaysProducesTheSameHash`    | Fact | Same content always produces the same hash.  |
| `DifferentContentProducesDifferentHashes` | Fact | Different content produces different hashes. |
| `HashIsThirtyTwoLowercaseHexCharacters`   | Fact | Hash is thirty two lowercase hex characters. |
| `EmptyStringHashesWithoutThrowing`        | Fact | Empty string hashes without throwing.        |
| `UnicodeContentHashesConsistently`        | Fact | Unicode content hashes consistently.         |

### InfrastructureChunkerTests

`Jube.Test.Rag.InfrastructureChunkerTests` — 11 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                               |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `EveryClusterChunkCarriesTheReferenceClusterCaveat`                         | Fact | Every cluster chunk carries the reference cluster caveat.                              |
| `YamlOutsideTheClusterIsStillInfrastructureButClaimsNothingAboutTheCluster` | Fact | Yaml outside the cluster is still infrastructure but claims nothing about the cluster. |
| `SmallFileStaysOneChunkThatIsItsOwnRootAndLeaf`                             | Fact | Small file stays one chunk that is its own root and leaf.                              |
| `ShellScriptIsNeverSplitHoweverLongItIs`                                    | Fact | Shell script is never split however long it is.                                        |
| `OversizedYamlSplitsPerTopLevelKeyUnderAContainerChunk`                     | Fact | Oversized yaml splits per top level key under a container chunk.                       |
| `AnOversizedKeySplitsOneLevelDeeperSoEachServiceIsItsOwnChunk`              | Fact | An oversized key splits one level deeper so each service is its own chunk.             |
| `ContainerListsItsKeysInsteadOfDuplicatingEveryLeafsBytes`                  | Fact | Container lists its keys instead of duplicating every leafs bytes.                     |
| `EveryChunkCarriesTheGitHubLinkAndTheInfrastructureCategory`                | Fact | Every chunk carries the git hub link and the infrastructure category.                  |
| `ConfigIsFencedSoIndentationSensitiveMaterialSurvives`                      | Fact | Config is fenced so indentation sensitive material survives.                           |
| `ChunkingIsDeterministicSoHashesAreStableAcrossRuns`                        | Fact | Chunking is deterministic so hashes are stable across runs.                            |
| `LineNumbersArePopulatedButNeverPartOfTheHashedText`                        | Fact | Line numbers are populated but never part of the hashed text.                          |

### MarkdownChunkerTests

`Jube.Test.Rag.MarkdownChunkerTests` — 35 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                 |
|------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `EmptyDocumentProducesJustThePageChunk`                                      | Fact | Empty document produces just the page chunk.                                             |
| `PageTitleDefaultsToTheFileNameWhenThereIsNoFrontMatter`                     | Fact | Page title defaults to the file name when there is no front matter.                      |
| `FrontMatterTitleOverridesTheFileNameBasedDefault`                           | Fact | Front matter title overrides the file name based default.                                |
| `FrontMatterProducesItsOwnChunkParentedToThePage`                            | Fact | Front matter produces its own chunk parented to the page.                                |
| `NoFrontMatterMeansNoFrontMatterChunk`                                       | Fact | No front matter means no front matter chunk.                                             |
| `BreadcrumbIsBuiltFromGrandParentAndParentFrontMatter`                       | Fact | Breadcrumb is built from grand parent and parent front matter.                           |
| `AShortSectionsBodyAlsoIncludesItsOwnHeadingLineAsTheFirstLine`              | Fact | A short sections body also includes its own heading line as the first line.              |
| `SingleHeadingWithNoNestedHeadingsProducesASectionButNoSectionGroup`         | Fact | Single heading with no nested headings produces a section but no section group.          |
| `HeadingWithNestedHeadingsProducesASectionGroupContainerAsWellAsEachSection` | Fact | Heading with nested headings produces a section group container as well as each section. |
| `SectionParentHashPointsAtItsOwnSectionGroupWhenItHasOne`                    | Fact | Section parent hash points at its own section group when it has one.                     |
| `HeadingLevelFiveAndBelowStaysEmbeddedInItsEnclosingSection`                 | Fact | Heading level five and below stays embedded in its enclosing section.                    |
| `HeadingLevelFourNowProducesItsOwnSectionInsteadOfStayingEmbedded`           | Fact | Heading level four now produces its own section instead of staying embedded.             |
| `LongSectionSplitsIntoNumberedSectionPartsBeneathAWholeSectionContainer`     | Fact | Long section splits into numbered section parts beneath a whole section container.       |
| `AnUnsplitSectionIsItselfTheMatchTarget`                                     | Fact | An unsplit section is itself the match target.                                           |
| `TableRowsInASplitSectionHangOffTheSectionNotTheSubtreeAboveIt`              | Fact | Table rows in a split section hang off the section not the subtree above it.             |
| `AParagraphBiggerThanTheSplitTargetStaysWholeRatherThanBeingCutMidThought`   | Fact | A paragraph bigger than the split target stays whole rather than being cut mid thought.  |
| `TheHeadingLineItselfCountsAsALeadingFragmentOfTheSectionsOwnContent`        | Fact | The heading line itself counts as a leading fragment of the sections own content.        |
| `ShortSectionUnderTheLimitStaysAsOneSection`                                 | Fact | Short section under the limit stays as one section.                                      |
| `TableInsideASectionProducesOneTableRowChunkPerDataRow`                      | Fact | Table inside a section produces one table row chunk per data row.                        |
| `TableRowIsLabeledUsingTheHeaderRow`                                         | Fact | Table row is labeled using the header row.                                               |
| `TableRowKeepsTheRawOriginalRowTextForGrepFidelity`                          | Fact | Table row keeps the raw original row text for grep fidelity.                             |
| `ABoldOnlySingleCellRowBecomesAGroupLabelInsteadOfADataRow`                  | Fact | A bold only single cell row becomes a group label instead of a data row.                 |
| `EscapedPipeInACellIsNotTreatedAsAColumnSeparator`                           | Fact | Escaped pipe in a cell is not treated as a column separator.                             |
| `HeadingSyntaxInsideAFencedCodeBlockIsNotTreatedAsARealHeading`              | Fact | Heading syntax inside a fenced code block is not treated as a real heading.              |
| `TableSyntaxInsideAFencedCodeBlockIsNotExtractedAsARealTable`                | Fact | Table syntax inside a fenced code block is not extracted as a real table.                |
| `DocChunkQualifiedNameCombinesBreadcrumbAndHeadingPath`                      | Fact | Doc chunk qualified name combines breadcrumb and heading path.                           |
| `UnterminatedFrontMatterDelimiterIsTreatedAsNoFrontMatterRatherThanThrowing` | Fact | Unterminated front matter delimiter is treated as no front matter rather than throwing.  |
| `UnterminatedCodeFenceDoesNotThrow`                                          | Fact | Unterminated code fence does not throw.                                                  |
| `FrontMatterKeyWithNoValueIsIgnoredRatherThanProducingAnEmptyEntry`          | Fact | Front matter key with no value is ignored rather than producing an empty entry.          |
| `FaqPageSplitsOnePerQuestionRegardlessOfTotalLength`                         | Fact | Faq page splits one per question regardless of total length.                             |
| `FaqEntryNameCarriesTheQuestionTextAsItsLabel`                               | Fact | Faq entry name carries the question text as its label.                                   |
| `FaqModeToleratesAQLineWithoutBoldWrapping`                                  | Fact | Faq mode tolerates aq line without bold wrapping.                                        |
| `NonFaqPageWithQAndALinesUsesTheGenericLengthBasedSplitInstead`              | Fact | Non faq page with q and a lines uses the generic length based split instead.             |
| `FaqPageSectionWithNoQuestionBoundaryFallsBackToTheGenericPath`              | Fact | Faq page section with no question boundary falls back to the generic path.               |
| `FaqDetectionIsCaseInsensitiveAndTrimmed`                                    | Fact | Faq detection is case insensitive and trimmed.                                           |

### MarkdownEscapeTests

`Jube.Test.Rag.MarkdownEscapeTests` — 8 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                          |
|-------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AppendCodeBlockUsesThreeBackticksWhenContentHasNone`                   | Fact | Append code block uses three backticks when content has none.                     |
| `AppendCodeBlockWidensTheFenceWhenContentAlreadyContainsThreeBackticks` | Fact | Append code block widens the fence when content already contains three backticks. |
| `AppendCodeBlockWidensBeyondALongerExistingRun`                         | Fact | Append code block widens beyond a longer existing run.                            |
| `AppendCodeBlockOmitsTheLanguageTagWhenNoneGiven`                       | Fact | Append code block omits the language tag when none given.                         |
| `InlineCodeUsesOneBacktickForPlainContent`                              | Fact | Inline code uses one backtick for plain content.                                  |
| `InlineCodeWidensWhenContentContainsABacktick`                          | Fact | Inline code widens when content contains a backtick.                              |
| `InlineCodePadsWithASpaceWhenContentStartsWithABacktick`                | Fact | Inline code pads with a space when content starts with a backtick.                |
| `InlineCodeHandlesEmptyContent`                                         | Fact | Inline code handles empty content.                                                |

### MemberBlockChunkerTests

`Jube.Test.Rag.MemberBlockChunkerTests` — 17 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                          |
|-------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `AShortMemberIsNotSplitAtAll`                                           | Fact | A short member is not split at all.                                               |
| `ALongMemberKeepsItsOwnChunkAndAlsoEmitsBlocksBeneathIt`                | Fact | A long member keeps its own chunk and also emits blocks beneath it.               |
| `EveryBlockIsSmallerThanTheMemberItCameFrom`                            | Fact | Every block is smaller than the member it came from.                              |
| `BlocksCoverTheBodyInOrderWithoutOverlapping`                           | Fact | Blocks cover the body in order without overlapping.                               |
| `ABlockIsNamedByTheDevelopersOwnCommentWhenThereIsOne`                  | Fact | A block is named by the developers own comment when there is one.                 |
| `ABlockFallsBackToItsOpeningLineWhenThereIsNoComment`                   | Fact | A block falls back to its opening line when there is no comment.                  |
| `AWholeBodyWrappedInOneStatementSplitsOnTheBoundariesInsideIt`          | Fact | A whole body wrapped in one statement splits on the boundaries inside it.         |
| `AnOversizedBlockNestsAThirdTierBeneathItself`                          | Fact | An oversized block nests a third tier beneath itself.                             |
| `AMemberWithNoInternalBoundaryToCutOnIsLeftWhole`                       | Fact | A member with no internal boundary to cut on is left whole.                       |
| `TinyStatementsAreMergedIntoTheirNeighbourRatherThanEmittedAsFragments` | Fact | Tiny statements are merged into their neighbour rather than emitted as fragments. |
| `AnAccessorWithRealLogicIsSplitTheSameWayAMethodIs`                     | Fact | An accessor with real logic is split the same way a method is.                    |
| `TwoIdenticalBlocksInOneMemberDoNotCollideOnTheSameHash`                | Fact | Two identical blocks in one member do not collide on the same hash.               |
| `ABlockCarriesItsMembersSignatureButNotItsXmlDoc`                       | Fact | A block carries its members signature but not its xml doc.                        |
| `BlockLineNumbersPointAtTheBlocksOwnStatementsNotTheWholeMember`        | Fact | Block line numbers point at the blocks own statements not the whole member.       |
| `ALocalFunctionStaysWithItsBlockRatherThanBecomingAChunkOfItsOwn`       | Fact | A local function stays with its block rather than becoming a chunk of its own.    |
| `ABlockInsideAnElseIfKeepsItsRealLineNumbers`                           | Fact | A block inside an else if keeps its real line numbers.                            |
| `AMalformedBodyNeitherThrowsNorEmitsBlocks`                             | Fact | A malformed body neither throws nor emits blocks.                                 |

### OversizedChunkSplitterTests

`Jube.Test.Rag.OversizedChunkSplitterTests` — 7 tests. Category: Unit.

| Test                                                    | Kind | Verifies                                                         |
|---------------------------------------------------------|------|------------------------------------------------------------------|
| `LeavesAChunkAtOrUnderTheCapUntouched`                  | Fact | Leaves a chunk at or under the cap untouched.                    |
| `LeavesANonMatchTargetUntouchedNoMatterHowBig`          | Fact | Leaves a non match target untouched no matter how big.           |
| `DemotesAnOversizedMatchTargetAndEmitsCappedParts`      | Fact | Demotes an oversized match target and emits capped parts.        |
| `PartsCoverTheOriginalContentInOrderWithNoLinesDropped` | Fact | Parts cover the original content in order with no lines dropped. |
| `NeverSplitsALineEvenWhenOneLineAloneExceedsTheCap`     | Fact | Never splits a line even when one line alone exceeds the cap.    |
| `PackLinesNeverExceedsTheCapWhenABoundaryExists`        | Fact | Pack lines never exceeds the cap when a boundary exists.         |
| `IsIdempotentOnAlreadyCappedParts`                      | Fact | Is idempotent on already capped parts.                           |

### PostgresTextTests

`Jube.Test.Rag.PostgresTextTests` — 5 tests. Category: Unit.

| Test                                             | Kind   | Verifies                                               |
|--------------------------------------------------|--------|--------------------------------------------------------|
| `TextWithoutANulIsHandedBackUntouched`           | Fact   | Text without a nul is handed back untouched.           |
| `EveryNulIsReplacedAndCounted`                   | Fact   | Every nul is replaced and counted.                     |
| `TheRealFixtureThatBrokeASyncIsNeutralised`      | Fact   | The real fixture that broke a sync is neutralised.     |
| `OtherControlAndInvisibleCharactersAreLeftAlone` | Theory | Other control and invisible characters are left alone. |
| `EmptyTextIsNotASpecialCase`                     | Fact   | Empty text is not a special case.                      |

### RagExtractionFidelityTests

`Jube.Test.Rag.RagExtractionFidelityTests` — 3 tests. Category: Convention.

The extraction of the fixture files agrees with the committed corpus: every chunk of a fixture file is a chunk of the
corpus and every corpus chunk of those files is produced again by the extraction.

| Test                                                                        | Kind | Verifies                                                                                 |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `EveryChunkOfAFixtureFileHashesToAChunkOfTheCommittedCorpus`                | Fact | Every chunk of a fixture file hashes to a chunk of the committed corpus.                 |
| `EveryChunkOfTheCommittedCorpusForTheFixtureFilesIsProducedByTheExtraction` | Fact | Every chunk of the committed corpus for the fixture files is produced by the extraction. |
| `TheFixtureFilesCoverTheChunkKindsTheFidelityClaimIsMadeFor`                | Fact | The fixture files cover the chunk kinds the fidelity claim is made for.                  |

### SourceFileScannerTests

`Jube.Test.Rag.SourceFileScannerTests` — 18 tests. Category: Unit.

| Test                                                                   | Kind   | Verifies                                                                         |
|------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `FindsCsAndMdFilesByDefault`                                           | Fact   | Finds cs and md files by default.                                                |
| `SkipsMarkdownFilesWhenIncludeDocsIsFalse`                             | Fact   | Skips markdown files when include docs is false.                                 |
| `RecursesIntoSubdirectories`                                           | Fact   | Recurses into subdirectories.                                                    |
| `SkipsBuiltInExcludedDirectoriesByDefault`                             | Theory | Skips built in excluded directories by default.                                  |
| `SkipsEveryDotFolderUnconditionallyNotJustNamesOnAList`                | Theory | Skips every dot folder unconditionally not just names on a list.                 |
| `DotFolderExclusionCannotBeDefeatedByExcludedDirectoryNamesBeingEmpty` | Fact   | Dot folder exclusion cannot be defeated by excluded directory names being empty. |
| `SkipsAdditionalUserSpecifiedExcludedDirectories`                      | Fact   | Skips additional user specified excluded directories.                            |
| `SkipsGeneratedLookingFilesByDefault`                                  | Theory | Skips generated looking files by default.                                        |
| `IncludesGeneratedLookingFilesWhenIncludeGeneratedIsTrue`              | Fact   | Includes generated looking files when include generated is true.                 |
| `EmptyDirectoryProducesNoFiles`                                        | Fact   | Empty directory produces no files.                                               |
| `ExtensionMatchingIsCaseInsensitive`                                   | Fact   | Extension matching is case insensitive.                                          |
| `YamlIsFoundAnywhereInTheTree`                                         | Fact   | Yaml is found anywhere in the tree.                                              |
| `EveryFileUnderTheInfrastructureRootIsFoundWhateverItsExtension`       | Fact   | Every file under the infrastructure root is found whatever its extension.        |
| `TheSameExtensionsOutsideTheInfrastructureRootAreStillIgnored`         | Fact   | The same extensions outside the infrastructure root are still ignored.           |
| `BinariesUnderTheInfrastructureRootAreSkipped`                         | Fact   | Binaries under the infrastructure root are skipped.                              |
| `ScanningTheSameFolderTwiceReturnsTheSameFilesInTheSameOrder`          | Fact   | Scanning the same folder twice returns the same files in the same order.         |
| `FilesAreReturnedInOrdinalOrderOfTheirRelativePaths`                   | Fact   | Files are returned in ordinal order of their relative paths.                     |
| `ACancelledTokenStopsTheScan`                                          | Fact   | A cancelled token stops the scan.                                                |

### SourceLinksTests

`Jube.Test.Rag.SourceLinksTests` — 10 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                            |
|----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `CodeFileLinksToItsGitHubBlobUrl`                                    | Fact | Code file links to its git hub blob url.                                            |
| `CodeLinkNeverCarriesALineAnchor`                                    | Fact | Code link never carries a line anchor.                                              |
| `DocPageUnderTheDocsRootLinksToThePublishedSite`                     | Fact | Doc page under the docs root links to the published site.                           |
| `HeadingScopedChunkGetsThatHeadingsAnchor`                           | Fact | Heading scoped chunk gets that headings anchor.                                     |
| `AnchorSlugMatchesKramdownsRules`                                    | Fact | Anchor slug matches kramdowns rules.                                                |
| `HeadingThatSlugsToNothingYieldsNoDanglingHash`                      | Fact | Heading that slugs to nothing yields no dangling hash.                              |
| `MarkdownOutsideTheDocsRootLinksToGitHubNotAPageThatWouldFourOhFour` | Fact | Markdown outside the docs root links to git hub not a page that would four oh four. |
| `PathSegmentsAreEscapedButSeparatorsSurvive`                         | Fact | Path segments are escaped but separators survive.                                   |
| `UnconfiguredBaseMeansNoLinkRatherThanARelativeOne`                  | Fact | Unconfigured base means no link rather than a relative one.                         |
| `RenderedChunksCarryTheLinkInTheirHashedContent`                     | Fact | Rendered chunks carry the link in their hashed content.                             |

## Embedding client

The client that turns chunk text into vectors for the corpus, used by the platform's corpus sync and not by the build,
ported from the Chunker's embedding generator. Every test uses a fake engine and makes no network call, except the wire
tests, which talk to a stub on the loopback interface.

### RagEmbeddingBatchingTests

`Jube.Test.Rag.Embedding.RagEmbeddingBatchingTests` — 8 tests. Category: Unit.

Batch boundaries, the character cap and that vectors are matched to their texts whatever order the engine answers in.

| Test                                                                   | Kind   | Verifies                                                                     |
|------------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `TheRequestsAreTheBatchBoundariesOfSixtyFourAsync`                     | Theory | The requests are the batch boundaries of sixty four.                         |
| `ABatchSizeOfOneSendsOneRequestPerTextAsync`                           | Fact   | A batch size of one sends one request per text.                              |
| `TheCharacterCapCutsABatchBeforeTheItemCapDoesAsync`                   | Fact   | The character cap cuts a batch before the item cap does.                     |
| `EveryIndexLandsInExactlyOneBatchInOrder`                              | Fact   | Every index lands in exactly one batch in order.                             |
| `AnItemBiggerThanTheWholeBudgetStillGetsABatchOfItsOwn`                | Fact   | An item bigger than the whole budget still gets a batch of its own.          |
| `NothingToPlanGivesNoBatches`                                          | Fact   | Nothing to plan gives no batches.                                            |
| `VectorsReturnedOutOfOrderAreMatchedByTheirIndexNotTheirPositionAsync` | Theory | Vectors returned out of order are matched by their index not their position. |
| `ManyBatchesOnManyWorkersEachGetTheirOwnVectorsAsync`                  | Fact   | Many batches on many workers each get their own vectors.                     |

### RagEmbeddingCancellationTests

`Jube.Test.Rag.Embedding.RagEmbeddingCancellationTests` — 4 tests. Category: Unit.

Prompt cancellation that returns an outcome rather than throwing.

| Test                                                                         | Kind | Verifies                                                                          |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------|
| `ATokenCancelledBeforeTheCallMakesNoRequestAndThrowsNothingAsync`            | Fact | A token cancelled before the call makes no request and throws nothing.            |
| `CancellingWhileARequestIsInFlightReturnsPromptlyWithEverythingPendingAsync` | Fact | Cancelling while a request is in flight returns promptly with everything pending. |
| `CancellingDuringARetryWaitStopsTheWaitAsync`                                | Fact | Cancelling during a retry wait stops the wait.                                    |
| `WhatWasEmbeddedBeforeCancellationIsKeptAsync`                               | Fact | What was embedded before cancellation is kept.                                    |

### RagEmbeddingConcurrencyAndSecretsTests

`Jube.Test.Rag.Embedding.RagEmbeddingConcurrencyAndSecretsTests` — 6 tests. Category: Unit.

The concurrency limit, deterministic outcomes, a randomised fault property, and that the key and response bodies never
reach a log or an outcome.

| Test                                                                             | Kind   | Verifies                                                                                |
|----------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------|
| `NoMoreRequestsAreInFlightThanTheConcurrencyLimitAndTheLimitIsReachedAsync`      | Theory | No more requests are in flight than the concurrency limit and the limit is reached.     |
| `ASplitDoesNotExceedTheLimitEitherAsync`                                         | Fact   | A split does not exceed the limit either.                                               |
| `TheSameResponsesGiveTheSameOutcomeEveryTimeAsync`                               | Fact   | The same responses give the same outcome every time.                                    |
| `TheKeyAppearsInNoLogLineWarningOrItemWhateverGoesWrongAsync`                    | Fact   | The key appears in no log line warning or item whatever goes wrong.                     |
| `TheKeyIsNotInTheLogsWhenNoSettingsAreGivenAsync`                                | Fact   | The key is not in the logs when no settings are given.                                  |
| `WhateverTheEngineDoesNoTextEverReceivesAnotherTextsVectorAndNothingThrowsAsync` | Theory | Whatever the engine does no text ever receives another texts vector and nothing throws. |

### RagEmbeddingConfigurationTests

`Jube.Test.Rag.Embedding.RagEmbeddingConfigurationTests` — 7 tests. Category: Unit.

The embedding settings: nothing missing or unusable ever produces a request, and the platform setting names are read.

| Test                                                           | Kind   | Verifies                                                            |
|----------------------------------------------------------------|--------|---------------------------------------------------------------------|
| `AnythingMissingOrUnusableMeansNoRequestIsMadeAsync`           | Theory | Anything missing or unusable means no request is made.              |
| `NothingToEmbedWithNoSettingsIsCompleteAndSilentAsync`         | Fact   | Nothing to embed with no settings is complete and silent.           |
| `WithNoSettingsEveryTextWithAnExistingVectorStillKeepsItAsync` | Fact   | With no settings every text with an existing vector still keeps it. |
| `TheOptionsReadThePlatformSettingNames`                        | Fact   | The options read the platform setting names.                        |
| `TheSettingsWithNoKeyAreNotConfigured`                         | Fact   | The settings with no key are not configured.                        |
| `TheEndpointIsNormalisedToTheEmbeddingsRoute`                  | Theory | The endpoint is normalised to the embeddings route.                 |
| `ThePrintedFormOfTheOptionsNeverHoldsTheKey`                   | Fact   | The printed form of the options never holds the key.                |

### RagEmbeddingFailOpenTests

`Jube.Test.Rag.Embedding.RagEmbeddingFailOpenTests` — 27 tests. Category: Unit.

Every way the engine can fail or answer badly gives a typed outcome with the right texts pending and no vector ever
misassigned.

| Test                                                                        | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ARejectedKeyStopsAllFurtherRequestsAsync`                                  | Theory | A rejected key stops all further requests.                                        |
| `ARateLimitWithRetryAfterSecondsIsWaitedOutThenSucceedsAsync`               | Fact   | A rate limit with retry after seconds is waited out then succeeds.                |
| `ARateLimitWithRetryAfterADateWaitsUntilThatDateAsync`                      | Fact   | A rate limit with retry after a date waits until that date.                       |
| `ARateLimitWithNoRetryAfterBacksOffExponentiallyFromTwoSecondsAsync`        | Fact   | A rate limit with no retry after backs off exponentially from two seconds.        |
| `TheBackoffIsCappedAtTheMaximumDelayAsync`                                  | Fact   | The backoff is capped at the maximum delay.                                       |
| `RateLimitRetriesStopAtTheLimitAndNothingFurtherIsRequestedAsync`           | Fact   | Rate limit retries stop at the limit and nothing further is requested.            |
| `ARetryAfterBeyondTheMaximumIsNotWaitedForAsync`                            | Fact   | A retry after beyond the maximum is not waited for.                               |
| `ASingleTextRetriesAServerErrorFourTimesThenIsPendingAsync`                 | Theory | A single text retries a server error four times then is pending.                  |
| `ABatchRetriesAServerErrorOnceThenIsHalvedSoItCanBeSplitAsync`              | Fact   | A batch retries a server error once then is halved so it can be split.            |
| `AFailedBatchIsHalvedAndTheHalfThatSucceedsKeepsItsVectorsAsync`            | Fact   | A failed batch is halved and the half that succeeds keeps its vectors.            |
| `ATooLargeOrTimedOutStatusIsSplitWithoutBeingRetriedAsync`                  | Theory | A too large or timed out status is split without being retried.                   |
| `AClientErrorIsAVerdictOnTheRequestSoItIsNotRetriedOrSplitAsync`            | Theory | A client error is a verdict on the request so it is not retried or split.         |
| `ATransportFailureIsRetriedThreeTimesThenStopsEverythingAsUnreachableAsync` | Theory | A transport failure is retried three times then stops everything as unreachable.  |
| `ATransportFailureThatClearsOnRetryLosesNothingAsync`                       | Fact   | A transport failure that clears on retry loses nothing.                           |
| `ASingleTextThatTimesOutIsRetriedThenPendingAsTimeoutAsync`                 | Fact   | A single text that times out is retried then pending as timeout.                  |
| `ABatchThatTimesOutIsSplitAndTheFastHalvesKeepTheirVectorsAsync`            | Fact   | A batch that times out is split and the fast halves keep their vectors.           |
| `AMalformedBodyIsAnOutcomeNotAnExceptionAsync`                              | Theory | A malformed body is an outcome not an exception.                                  |
| `AWrongNumberOfVectorsAssignsNoneToAnyTextAsync`                            | Fact   | A wrong number of vectors assigns none to any text.                               |
| `TooManyVectorsAreAlsoACountMismatchAsync`                                  | Fact   | Too many vectors are also a count mismatch.                                       |
| `AnIndexOutOfRangeAssignsNoVectorToAnyTextAsync`                            | Theory | An index out of range assigns no vector to any text.                              |
| `ADuplicatedIndexIsRefusedForTheBatchAndRecoveredBySplittingItAsync`        | Fact   | A duplicated index is refused for the batch and recovered by splitting it.        |
| `AVectorOfTheWrongWidthIsDiscardedAndTheOthersInTheBatchKeepTheirsAsync`    | Fact   | A vector of the wrong width is discarded and the others in the batch keep theirs. |
| `AnEmptyVectorOrOneTooWideIsAlsoDiscardedAsync`                             | Fact   | An empty vector or one too wide is also discarded.                                |
| `AVectorWithAValueThatIsNotAFiniteNumberIsDiscardedAsync`                   | Theory | A vector with a value that is not a finite number is discarded.                   |
| `ABodyLargerThanTheLimitIsRefusedNotBufferedAsync`                          | Fact   | A body larger than the limit is refused not buffered.                             |
| `AnEngineThatKeepsFailingIsGivenUpOnAfterTheConsecutiveFailureLimitAsync`   | Fact   | An engine that keeps failing is given up on after the consecutive failure limit.  |
| `ASuccessResetsTheConsecutiveFailureCountAsync`                             | Fact   | A success resets the consecutive failure count.                                   |

### RagEmbeddingRequestTests

`Jube.Test.Rag.Embedding.RagEmbeddingRequestTests` — 15 tests. Category: Unit.

The request body and headers, the cut and cleaning of text, empty text, duplicate texts, and that a text with an
existing vector is never sent.

| Test                                                                                      | Kind | Verifies                                                                                               |
|-------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `TheRequestBodyHoldsTheModelTheInputsAndTheEncodingFormatAndNothingElseAsync`             | Fact | The request body holds the model the inputs and the encoding format and nothing else.                  |
| `DimensionsAreSentOnlyWhenAskedForAsync`                                                  | Fact | Dimensions are sent only when asked for.                                                               |
| `TheKeyTravelsOnlyAsABearerHeaderToTheEmbeddingsRouteAsync`                               | Fact | The key travels only as a bearer header to the embeddings route.                                       |
| `TheOnlyTextSentIsTheChunkTextAsync`                                                      | Fact | The only text sent is the chunk text.                                                                  |
| `TextLongerThanTheLimitIsCutAtSixteenThousandCharactersAsync`                             | Fact | Text longer than the limit is cut at sixteen thousand characters.                                      |
| `TextOfExactlyTheLimitIsNotCutAsync`                                                      | Fact | Text of exactly the limit is not cut.                                                                  |
| `TheCutNeverSplitsASurrogatePairAsync`                                                    | Fact | The cut never splits a surrogate pair.                                                                 |
| `NonAsciiTextRoundTripsExactlyAsync`                                                      | Fact | Non ascii text round trips exactly.                                                                    |
| `ALoneSurrogateIsReplacedSoTheRequestIsStillValidAsync`                                   | Fact | A lone surrogate is replaced so the request is still valid.                                            |
| `EmptyAndWhitespaceTextIsNeverSentAndIsPendingAsync`                                      | Fact | Empty and whitespace text is never sent and is pending.                                                |
| `UnchangedTextWithAnExistingVectorIsNeverSentAsync`                                       | Fact | Unchanged text with an existing vector is never sent.                                                  |
| `OnlyTheTextsWithNoVectorAreSentWhenSomeHaveOneAsync`                                     | Fact | Only the texts with no vector are sent when some have one.                                             |
| `AnExistingVectorOfTheWrongWidthOrWithANonFiniteValueIsNotTrustedAndIsEmbeddedAgainAsync` | Fact | An existing vector of the wrong width or with a non finite value is not trusted and is embedded again. |
| `TheSameTextTwiceIsSentOnceAndBothKeysGetItsVectorAsync`                                  | Fact | The same text twice is sent once and both keys get its vector.                                         |
| `TwoTextsThatDifferOnlyBeyondTheCutShareOneRequestedVectorAsync`                          | Fact | Two texts that differ only beyond the cut share one requested vector.                                  |

### RagEmbeddingWireTests

`Jube.Test.Rag.Embedding.RagEmbeddingWireTests` — 6 tests. Category: Unit.

The real HTTP behaviour against a loopback stub: bearer key, refused connection, unknown host, 401, no redirect
following, timeout.

| Test                                                                 | Kind | Verifies                                                                    |
|----------------------------------------------------------------------|------|-----------------------------------------------------------------------------|
| `ARealRoundTripOverLoopbackSendsTheBearerKeyAndReadsTheVectorsAsync` | Fact | A real round trip over loopback sends the bearer key and reads the vectors. |
| `ARefusedConnectionIsAnOutcomeNotAnExceptionAsync`                   | Fact | A refused connection is an outcome not an exception.                        |
| `AnUnresolvableHostIsAnOutcomeNotAnExceptionAsync`                   | Fact | An unresolvable host is an outcome not an exception.                        |
| `ARejectedKeyOverTheWireIsReportedAndTheBodyTextIsNotCarriedAsync`   | Fact | A rejected key over the wire is reported and the body text is not carried.  |
| `ARedirectIsNotFollowedSoTheKeyGoesNowhereElseAsync`                 | Fact | A redirect is not followed so the key goes nowhere else.                    |
| `ARequestThatTimesOutOverTheWireIsAnOutcomeAsync`                    | Fact | A request that times out over the wire is an outcome.                       |

### RagCorpusBatchedWriteBackTests

`Jube.Test.Rag.Building.RagCorpusBatchedWriteBackTests` — 2 tests. Category: Unit.

The write-back is called once for each returned request, so a source whose chunks span requests is written more than
once; the writer is idempotent and the result is what a single write back gives.

| Test                                                                                               | Kind | Verifies                                                                                                         |
|----------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `ASourceWrittenBackInSeveralBatchesAndAgainIsByteIdenticalToASingleWriteBackOfTheSameVectorsAsync` | Fact | A source written back in several batches and again is byte identical to a single write back of the same vectors. |
| `WritingTheSameBatchAgainChangesNoFileAsync`                                                       | Fact | Writing the same batch again changes no file.                                                                    |

### RagCorpusEmbedderTests

`Jube.Test.Rag.Building.RagCorpusEmbedderTests` — 7 tests. Category: Unit.

The build-time embedding of the corpus against a sandbox corpus and a stub engine: every chunk in state Pending is sent
in slices, each answered batch is written into its corpus file at half precision, only vectors actually written are
counted, a fatal or empty slice stops the run, and a rerun sends only what is still pending.

| Test                                                                              | Kind   | Verifies                                                                                                                                                           |
|-----------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `PendingChunksAreEmbeddedAndWrittenIntoTheirCorpusFilesAtHalfPrecisionAsync`      | Fact   | Every pending chunk is sent once and written at half precision with state Embedded, the report counts them all and nothing is left pending.                        |
| `ASecondRunSendsNothingAndChangesNoFileAsync`                                     | Fact   | A second run plans nothing, sends no request and changes no file.                                                                                                  |
| `AFatalAnswerPartWayStopsKeepsWhatWasObtainedAndTheRerunSendsOnlyTheRestAsync`    | Theory | NotConfigured or Unauthorized after a first answered slice stops the run with that reason, keeps the first slice in the corpus, and the rerun sends only the rest. |
| `ASliceThatObtainsNothingStopsTheRunWithItsTransientReasonAsync`                  | Theory | A slice that obtains nothing with a transient reason stops the run with that reason and no further slice is sent.                                                  |
| `ASliceThatObtainsSomeVectorsGoesOnToTheNextSliceAsync`                           | Fact   | A slice that obtains some vectors goes on to the next slice and the rest stay outstanding.                                                                         |
| `AnUnusableVectorIsNotWrittenAndTheChunkStaysPendingAsync`                        | Theory | A vector of the wrong width or holding NaN is not written, no file changes and the chunk stays pending.                                                            |
| `AChunkReportedThroughTheBatchCallbackAndAgainInTheFinalResultIsWrittenOnceAsync` | Fact   | A chunk reported through the batch callback and again in the final result is written and counted once.                                                             |

### RagEmbeddingBatchCallbackTests

`Jube.Test.Rag.Embedding.RagEmbeddingBatchCallbackTests` — 3 tests. Category: Unit.

The embedding client reports every request that returned vectors as it returns, so the caller keeps them even when a
later request is rate limited.

| Test                                                                                             | Kind | Verifies                                                                                                       |
|--------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `EveryReturnedBatchIsReportedAtOnceAndARateLimitLaterLeavesTheEarlierBatchesWithTheCallerAsync`  | Fact | Every returned batch is reported at once and a rate limit later leaves the earlier batches with the caller.    |
| `ABatchWithTheSameTextTwiceReportsBothInputsOfTheSharedVectorAsync`                              | Fact | A batch with the same text twice reports both inputs of the shared vector.                                     |
| `ARetryAfterWithinTheCapIsStillWaitedOutByTheClientAndNothingIsReportedForTheFailedRequestAsync` | Fact | A retry after within the cap is still waited out by the client and nothing is reported for the failed request. |

### RagCorpusPathsTests

`Jube.Test.Rag.Building.RagCorpusPathsTests` — 9 tests. Category: Unit.

The corpus file of a source and the names the step owns: short paths unchanged, long paths shortened the same way every
time, the longest corpus path, what is a hash, and which file names are corpus or temporary files.

| Test                                                                                          | Kind | Verifies                                                                                                     |
|-----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------|
| `AShortSourcePathIsUsedAsTheDirectoryUnchanged`                                               | Fact | Ashort source path is used as the directory unchanged.                                                       |
| `ALongSourcePathIsCutToItsFirstHundredAndTwentyCharactersATildeAndEightHexadecimalCharacters` | Fact | Along source path is cut to its first hundred and twenty characters atilde and eight hexadecimal characters. |
| `TheSameLongPathIsShortenedTheSameWayEveryTime`                                               | Fact | The same long path is shortened the same way every time.                                                     |
| `TwoLongPathsThatShareTheirFirstHundredAndTwentyCharactersGetDifferentDirectories`            | Fact | Two long paths that share their first hundred and twenty characters get different directories.               |
| `ACorpusPathNeverExceedsTheLimitWhateverTheSourcePathLength`                                  | Fact | Acorpus path never exceeds the limit whatever the source path length.                                        |
| `TheCorpusFileOfASourceIsItsPathWithTheExtensionAndALongPathIsShortenedFirst`                 | Fact | The corpus file of a source is its path with the extension and a long path is shortened first.               |
| `OnlyThirtyTwoLowerCaseHexadecimalCharactersAreAHash`                                         | Fact | Only thirty two lower case hexadecimal characters are a hash.                                                |
| `AnyNameWithTheExtensionIsACorpusFileName`                                                    | Fact | Any name with the extension is a corpus file name.                                                           |
| `CorpusFilesAndTemporaryFilesAreManagedAndNothingElseIs`                                      | Fact | Corpus files and temporary files are managed and nothing else is.                                            |

### RagCorpusCodecTests

`Jube.Test.Rag.Building.RagCorpusCodecTests` — 7 tests. Category: Unit.

The contract of a corpus file: one uncompressed MessagePack file per source with a header (format version, source path,
SHA-256 of the source, width) and its rows, each vector at half precision. A file is read back exactly as written,
always serialises to the same bytes, and a file of another format version is rejected.

| Test                                                               | Kind   | Verifies                                                                         |
|--------------------------------------------------------------------|--------|----------------------------------------------------------------------------------|
| `AFileIsReadBackWithItsHeaderAndEveryRowAndVectorExactlyAsWritten` | Fact   | A file is read back with its header and every row and vector exactly as written. |
| `ManyRowsRoundTripInOrder`                                         | Fact   | Many rows round trip in order.                                                   |
| `TheSameFileAlwaysSerialisesToTheSameBytes`                        | Fact   | The same file always serialises to the same bytes.                               |
| `AVectorTakesTwoBytesADimensionAndTheFileIsNotCompressed`          | Fact   | A vector takes two bytes a dimension and the file is not compressed.             |
| `AFileOfAnotherFormatVersionIsRejected`                            | Theory | A file of another format version is rejected.                                    |
| `AFileWithNoSourcePathOrARowWithNoHashIsRejected`                  | Fact   | A file with no source path or a row with no hash is rejected.                    |
| `ATruncatedFileOrAFileOfThePerChunkLayoutIsRejected`               | Fact   | A truncated file or a file of the per chunk layout is rejected.                  |

### RagHalfVectorTests

`Jube.Test.Rag.Building.RagHalfVectorTests` — 7 tests. Category: Unit.

The half precision encoding of a vector: two bytes a dimension little endian, a round trip within the tolerance of half
precision, and the rejection of odd lengths, the wrong width and values that are not finite at half precision.

| Test                                                                     | Kind   | Verifies                                                                            |
|--------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------|
| `AVectorRoundTripsThroughHalfPrecisionWithinTheToleranceOfHalfPrecision` | Fact   | A vector round trips through half precision within the tolerance of half precision. |
| `ValuesHalfPrecisionHoldsExactlyRoundTripExactly`                        | Fact   | Values half precision holds exactly round trip exactly.                             |
| `EveryDimensionTakesTwoBytesLittleEndian`                                | Fact   | Every dimension takes two bytes little endian.                                      |
| `AnOddNumberOfBytesCannotBeDecoded`                                      | Fact   | An odd number of bytes cannot be decoded.                                           |
| `AVectorOfTheRightWidthAndFiniteValuesIsUsable`                          | Fact   | A vector of the right width and finite values is usable.                            |
| `NoVectorAnOddLengthOrTheWrongWidthIsNotUsable`                          | Fact   | No vector an odd length or the wrong width is not usable.                           |
| `AVectorHoldingAValueThatIsNotFiniteAtHalfPrecisionIsNotUsable`          | Theory | A vector holding a value that is not finite at half precision is not usable.        |

### RagChunkIdsTests

`Jube.Test.Rag.Building.RagChunkIdsTests` — 6 tests. Category: Unit.

The category, kind and routing domain identifiers written into corpus files: category and kind equal the enumerations of
the table, and the routing domains are exactly the agents the Ask Jooby router routes to.

| Test                                                      | Kind | Verifies                                                            |
|-----------------------------------------------------------|------|---------------------------------------------------------------------|
| `EveryCategoryTheTableKnowsHasTheSameIdHere`              | Fact | Every category the table knows has the same id here.                |
| `EveryKindTheTableKnowsHasTheSameIdHere`                  | Fact | Every kind the table knows has the same id here.                    |
| `AnUnknownNameIsNotResolved`                              | Fact | An unknown name is not resolved.                                    |
| `TheRoutingDomainsAreExactlyTheAgentsTheRouterCanRouteTo` | Fact | The routing domains are exactly the agents the router can route to. |
| `EveryDomainThePathRulesNameIsARoutingDomain`             | Fact | Every domain the path rules name is a routing domain.               |
| `NoDomainOrAnUnknownOneIsNotResolved`                     | Fact | No domain or an unknown one is not resolved.                        |

### RagCorpusLockTests

`Jube.Test.Rag.Building.RagCorpusLockTests` — 4 tests. Category: Unit.

Two builds over one corpus take turns by an advisory lock held in the temporary directory, so concurrent builds in a
shared tree never interleave their writes.

| Test                                                                                      | Kind | Verifies                                                                                            |
|-------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `TwoBuildsStartedTogetherOverOneCorpusBothSucceedAndLeaveExactlyTheCorpusOfOneBuildAsync` | Fact | Two builds started together over one corpus both succeed and leave exactly the corpus of one build. |
| `ABuildWaitsForTheLockAndGivesUpWithAnErrorWhenItIsNotReleasedInTimeAsync`                | Fact | Abuild waits for the lock and gives up with an error when it is not released in time.               |
| `CheckingDoesNotWaitForTheLockBecauseItWritesNothingAsync`                                | Fact | Checking does not wait for the lock because it writes nothing.                                      |
| `TheLockFileLivesInTheTemporaryDirectoryAndDiffersForEachCorpus`                          | Fact | The lock file lives in the temporary directory and differs for each corpus.                         |

### RagCorpusDigestTests

`Jube.Test.Rag.Building.RagCorpusDigestTests` — 9 tests. Category: Unit.

The digest of the directory, taken over the corpus files by path and bytes: it moves when a chunk is added, removed,
re-parented, moved by a line or embedded, or a file moves, and does not move when files are only touched or when files
that are not corpus files appear.

| Test                                                       | Kind | Verifies                                                        |
|------------------------------------------------------------|------|-----------------------------------------------------------------|
| `TheDigestDoesNotChangeWhenFilesAreOnlyTouchedAsync`       | Fact | The digest does not change when files are only touched.         |
| `TheDigestChangesWhenAChunkIsEmbeddedAsync`                | Fact | The digest changes when achunk is embedded.                     |
| `TheDigestChangesWhenAChunkIsAddedAsync`                   | Fact | The digest changes when achunk is added.                        |
| `TheDigestChangesWhenASourceIsRemovedAsync`                | Fact | The digest changes when asource is removed.                     |
| `TheDigestChangesWhenEveryLineOfAFileMovesByOneAsync`      | Fact | The digest changes when every line of afile moves by one.       |
| `TheDigestChangesWhenAChunkIsReParentedAsync`              | Fact | The digest changes when achunk is re parented.                  |
| `TheDigestIgnoresFilesThatAreNotCorpusFilesAsync`          | Fact | The digest ignores files that are not corpus files.             |
| `TheDigestChangesWhenACorpusFileIsMovedToAnotherPathAsync` | Fact | The digest changes when a corpus file is moved to another path. |
| `TheDigestOfAMissingOrEmptyCorpusIsStable`                 | Fact | The digest of amissing or empty corpus is stable.               |

### RagCorpusBuilderTests

`Jube.Test.Rag.Building.RagCorpusBuilderTests` — 31 tests. Category: Unit.

The writer of the corpus directory against small fixture trees, no network and no embedding: one file per source, the
header and routing domain of each file, determinism, a rebuild of an unchanged tree that writes nothing, incremental
writes, pending chunks, the write-back of vectors by the corpus sync and check mode.

| Test                                                                                                  | Kind | Verifies                                                                                                                             |
|-------------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------|
| `TheFirstBuildWritesOneCorpusFileForEverySourceHoldingEveryChunkOfItAsync`                            | Fact | The first build writes one corpus file for every source holding every chunk of it.                                                   |
| `EveryRowCarriesTheLinesAndParentOfItsChunkAndNoVectorAsync`                                          | Fact | Every row carries the lines and parent of its chunk and no vector.                                                                   |
| `RowsAreInStartLineOrderAsync`                                                                        | Fact | Rows are in start line order.                                                                                                        |
| `EveryFileNamesTheSourceHashTheRouteAndTheRoutingDomainOfItsSourceAsync`                              | Fact | Every file names the source hash the route and the routing domain of its source.                                                     |
| `ARouteLongerThanTheColumnIsCutToTheColumnAndAFileGivenNoSourceHashIsGivenAStableOne`                 | Fact | A route longer than the column is cut to the column and a file given no source hash is given a stable one.                           |
| `AMatchTargetWithNoVectorIsStateTwoAndAReadingTierChunkStateZeroAsync`                                | Fact | Amatch target with no vector is state two and areading tier chunk state zero.                                                        |
| `NoRowCarriesAVectorUntilOneIsWrittenBackAndThenOnlyMatchTargetsDoAtHalfPrecisionAsync`               | Fact | No row carries a vector until one is written back and then only match targets do at half precision.                                  |
| `AWriteBackThroughTheWriterFollowedByAGeneratorRunChangesNothingAsync`                                | Fact | Awrite back through the writer followed by agenerator run changes nothing.                                                           |
| `AFileWrittenBackIsByteIdenticalToTheCodecWritingTheSameFileWithTheVectorsAsync`                      | Fact | A file written back is byte identical to the codec writing the same file with the vectors.                                           |
| `WritingBackAVectorForANonMatchTargetOrAnUnknownHashChangesNothingAsync`                              | Fact | Writing back avector for anon match target or an unknown hash changes nothing.                                                       |
| `AWriteBackOfAVectorOfTheWrongWidthIsSkippedAsync`                                                    | Fact | A write back of a vector of the wrong width is skipped.                                                                              |
| `PendingRowsAreCountedInTheFilesAndShrinkAsVectorsAreWrittenBackAsync`                                | Fact | Pending rows are counted in the files and shrink as vectors are written back.                                                        |
| `TwoBuildsOfTheSameTreeGiveByteIdenticalDirectoriesWhateverTheParallelismAsync`                       | Fact | Two builds of the same tree give byte identical directories whatever the parallelism.                                                |
| `ASecondBuildOverAnUnchangedTreeWritesAndDeletesNothingAndLeavesEveryFileByteIdenticalAsync`          | Fact | A second build over an unchanged tree writes and deletes nothing and leaves every file byte identical.                               |
| `ChangingOneSourceRewritesOnlyItsFileAndKeepsTheVectorsOfItsUnchangedChunksAsync`                     | Fact | Changing one source rewrites only its file and keeps the vectors of its unchanged chunks.                                            |
| `ShiftingEveryLineOfACodeFileRewritesItsFileAndKeepsEveryVectorAsync`                                 | Fact | Shifting every line of a code file rewrites its file and keeps every vector.                                                         |
| `WithNoVectorsTheBuildSucceedsWarnsOfMissingVectorsAndNamesTheEmbedBuildAsync`                        | Fact | With no vectors the build succeeds, warns of missing vectors and names the build with -p:RagEmbed=true and the commit of the corpus. |
| `AFullyEmbeddedCorpusRaisesNoWarningAsync`                                                            | Fact | Afully embedded corpus raises no warning.                                                                                            |
| `ACorruptCorpusFileIsRewrittenWholeWithItsMatchTargetsPendingAgainAsync`                              | Fact | A corrupt corpus file is rewritten whole with its match targets pending again.                                                       |
| `CheckModeWritesNothingEvenToACorpusThatDoesNotExistAsync`                                            | Fact | Check mode writes nothing even to acorpus that does not exist.                                                                       |
| `CheckModeFindsACurrentCorpusCurrentAndAStaleOneStaleWithoutTouchingItAsync`                          | Fact | Check mode finds acurrent corpus current and astale one stale without touching it.                                                   |
| `CheckModeFindsAMissingFileAndAnExtraOneStaleButPendingVectorsAloneAreNotStaleAsync`                  | Fact | Check mode finds a missing file and an extra one stale but pending vectors alone are not stale.                                      |
| `EveryHashHasExactlyOneRowInTheWholeCorpusAsync`                                                      | Fact | Every hash has exactly one row in the whole corpus.                                                                                  |
| `TheFileOfADeletedSourceIsRemovedAndEmptyParentsArePrunedAsync`                                       | Fact | The file of a deleted source is removed and empty parents are pruned.                                                                |
| `StrayCorpusAndTemporaryFilesAreDeletedAndFilesNobodyOwnsAreLeftAloneAsync`                           | Fact | Stray corpus and temporary files are deleted and files nobody owns are left alone.                                                   |
| `ParentLinksSurviveTheWriteAndTheReadIncludingTheChunksOfOversizedSplitsAsync`                        | Fact | Parent links survive the write and the read including the chunks of oversized splits.                                                |
| `AnUnknownCategoryOrKindIsWrittenAsUnknownAndNoted`                                                   | Fact | An unknown category or kind is written as unknown and noted.                                                                         |
| `ACorpusDirectoryInsideTheScannedTreeIsNotScannedItselfAsync`                                         | Fact | Acorpus directory inside the scanned tree is not scanned itself.                                                                     |
| `APageUnderTheSchemaDocumentsIsWrittenWithTheSchemaCategoryAndOtherPagesWithTheDocumentCategoryAsync` | Fact | Apage under the schema documents is written with the schema category and other pages with the document category.                     |
| `ThePhasesAreLoggedAsPlainTextLinesAsync`                                                             | Fact | The phases are logged as plain text lines.                                                                                           |
| `TheReportCountsAddUpAsync`                                                                           | Fact | The report counts add up.                                                                                                            |

### RagCorpusCarryTests

`Jube.Test.Rag.Building.RagCorpusCarryTests` — 3 tests. Category: Unit.

A vector follows its chunk by hash when the chunk moves from one source to another, whether the old source is deleted or
stays, and is not carried to a chunk whose content changed.

| Test                                                                       | Kind | Verifies                                                                                    |
|----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `AChunkMovedFromADeletedSourceToANewOneTakesItsVectorWithIt`               | Fact | A chunk moved from a deleted source to a new one takes its vector with it.                  |
| `AChunkMovedOutOfASourceThatStaysTakesItsVectorWithItAndTheRestKeepTheirs` | Fact | A chunk moved out of a source that stays takes its vector with it and the rest keep theirs. |
| `AVectorIsNotCarriedToAChunkWhoseContentChanged`                           | Fact | A vector is not carried to a chunk whose content changed.                                   |

### RagLegacyCorpusConversionTests

`Jube.Test.Rag.Building.RagLegacyCorpusConversionTests` — 4 tests. Category: Unit.

The one-off conversion of the per-chunk layout: a folder of LZ4 MessagePack chunk files is converted to one file with
its vectors kept, carried to a source a chunk moved to, dropped when of the wrong width, and the folder is removed;
check mode only reports it.

| Test                                                                                   | Kind | Verifies                                                                                                  |
|----------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `AFolderOfThePerChunkLayoutIsConvertedToOneFileWithItsVectorKeptAndTheFolderIsRemoved` | Fact | A folder of the per chunk layout is converted to one file with its vector kept and the folder is removed. |
| `AVectorInTheFolderOfASourceThatIsGoneIsCarriedToTheSourceTheChunkMovedTo`             | Fact | A vector in the folder of a source that is gone is carried to the source the chunk moved to.              |
| `AVectorOfTheWrongWidthInAFolderIsDroppedAndTheChunkIsPending`                         | Fact | A vector of the wrong width in a folder is dropped and the chunk is pending.                              |
| `CheckModeFindsAFolderOfThePerChunkLayoutStaleAndLeavesIt`                             | Fact | Check mode finds a folder of the per chunk layout stale and leaves it.                                    |

### RagRoutingDomainRulesTests

`Jube.Test.Rag.Building.RagRoutingDomainRulesTests` — 4 tests. Category: Unit.

The routing domain of a source worked out from its path: the deepest segment a rule names wins, generic folders such as
Models do not place a file, case is ignored, and a source no rule names has no domain.

| Test                                                          | Kind   | Verifies                                                                   |
|---------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `ASourceIsPlacedInTheDomainOfItsDeepestSegmentThatARuleNames` | Theory | A source is placed in the domain of its deepest segment that a rule names. |
| `ASourceNoRuleNamesHasNoDomain`                               | Theory | A source no rule names has no domain.                                      |
| `AModelsFolderDoesNotPlaceItsFilesInTheModelDomain`           | Fact   | A models folder does not place its files in the model domain.              |
| `ASegmentIsMatchedWhateverItsCase`                            | Fact   | A segment is matched whatever its case.                                    |

### RagGenerationTests

`Jube.Test.App.Rag.RagGenerationTests` — 20 tests. Category: Unit.

The command-line modes of Jube.App that generate and check the corpus: arguments, the CI switch, the two strict
switches, the warning format MSBuild reads, the embedding settings never being read without `--embed`, the embedding of
`--embed` through an injected engine, its refusal in check mode and under CI, and the command returning before the web
host is built.

| Test                                                                                   | Kind   | Verifies                                                                                                                                                                           |
|----------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OnlyTheTwoRagFlagsTakeTheApplicationOutOfServingMode`                                 | Theory | Only the two rag flags take the application out of serving mode.                                                                                                                   |
| `ARepositoryRootThatIsNotADirectoryIsRefusedWithExitCodeTwo`                           | Fact   | Arepository root that is not adirectory is refused with exit code two.                                                                                                             |
| `GeneratingWritesTheCorpusUnderTheRepositoryThenReportsItCurrentTheSecondTime`         | Fact   | Generating writes the corpus under the repository then reports it current the second time.                                                                                         |
| `TheCorpusDirectoryIsNeverScannedAsSourceSoTheSecondRunSeesTheSameFourSources`         | Fact   | The corpus directory is never scanned as source so the second run sees the same four sources.                                                                                      |
| `PendingChunksAreAWarningInTheFormatMsBuildReadsAndExitCodeZero`                       | Fact   | Pending chunks are awarning in the format ms build reads and exit code zero.                                                                                                       |
| `WithContinuousIntegrationSetTheGenerateFlagWritesNothingAndReportsTheCorpusStale`     | Fact   | With continuous integration set the generate flag writes nothing and reports the corpus stale.                                                                                     |
| `CheckingNeverWritesAndSaysCurrentOnlyWhenTheCorpusMatchesTheTree`                     | Fact   | Checking never writes and says current only when the corpus matches the tree.                                                                                                      |
| `ExcludedDirectoryNamesAreNotChunkedAtAnyDepth`                                        | Fact   | Excluded directory names are not chunked at any depth.                                                                                                                             |
| `TheApplicationHandlesTheFlagBeforeTheWebHostIsBuiltAndReturnsInsteadOfServingAsync`   | Fact   | The application handles the flag before the web host is built and returns instead of serving.                                                                                      |
| `PendingChunksAreAWarningNamingTheEmbedBuildByDefaultAndExitCodeZero`                  | Fact   | Pending chunks are a warning naming the build with -p:RagEmbed=true by default, and the exit code is zero.                                                                         |
| `StrictVectorsTurnsOnlyThePendingWarningIntoAnError`                                   | Fact   | Strict vectors turns only the pending warning into an error.                                                                                                                       |
| `StrictCurrentLeavesPendingVectorsAWarningAndOnlyAStaleCorpusAnError`                  | Fact   | Strict current leaves pending vectors awarning and only astale corpus an error.                                                                                                    |
| `WithContinuousIntegrationSetAStaleCorpusIsAWarningUnlessStrictCurrentAsksForMore`     | Fact   | With continuous integration set astale corpus is awarning unless strict current asks for more.                                                                                     |
| `WithoutEmbedTheGeneratorNeverReadsTheEmbeddingSettingsAndTheBannerSaysEmbeddingIsOff` | Fact   | Without --embed the generator never reads the embedding settings and the banner says embedding is off.                                                                             |
| `ARunAfterAWriteBackOfEveryVectorChangesNothingAndSaysTheCorpusIsComplete`             | Fact   | Arun after awrite back of every vector changes nothing and says the corpus is complete.                                                                                            |
| `EmbeddingInCheckModeOrUnderContinuousIntegrationIsRefusedAndTouchesNothing`           | Theory | --embed with --rag-check or under CI=true is refused with error JUBERAG003, creates no engine call and writes no corpus.                                                           |
| `EmbeddingWithAnEngineWritesEveryVectorIntoTheCorpusAndSaysToCommitIt`                 | Fact   | --embed with an injected engine writes every vector into the corpus, prints the embedding summary and one RESULT line saying to commit the corpus, and a second run sends nothing. |
| `AnEngineThatStopsTheEmbeddingIsAnErrorThatKeepsWhatWasObtained`                       | Theory | An engine that answers NotConfigured or obtains nothing under a rate limit gives exit code one and error JUBERAG003 naming the reason, with no RESULT line.                        |
| `ChunksTheEngineWouldNotEmbedAreAWarningOrWithStrictVectorsAnError`                    | Theory | Chunks left without a usable vector are warning JUBERAG001 with exit code zero, or error JUBERAG001 with exit code one under --strict-vectors.                                     |
| `WithoutEmbedTheEngineIsNeverCreated`                                                  | Fact   | Without --embed the engine factory is never called and the pending chunks stay pending.                                                                                            |

### RagCorpusStalenessTests

`Jube.Test.App.Rag.RagCorpusStalenessTests` — 1 test. Category: Unit.

The corpus committed with the tree is what the tree chunks to now.

| Test                                                                | Kind | Verifies                                                                   |
|---------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `TheCorpusCommittedWithTheTreeIsExactlyWhatTheTreeChunksToNowAsync` | Fact | The corpus committed with the tree is exactly what the tree chunks to now. |

## Recording the migrations without a database

Tests of `Jube.Schema`, step 1 of the schema constitution that the RAG corpus build depends on. The recorder runs the
`Up()` of every migration in `Jube.Migrations` in version order against a FluentMigrator context that has no connection,
renders each expression to Postgres SQL with FluentMigrator's own generator, and reports anything it could not record
without a database. The statements are then parsed with `pgsqlparser`, and every `DO` block is classified. The unit
tests need no database and no network, and a socket listener proves that recording attempts no connection. The one
Service test reads the migrated test database and compares the columns the recorded SQL creates with the catalogue; it
fails on a database that was migrated from an older tree.

### DoBlockInventoryTests

`Jube.Test.Schema.Recording.DoBlockInventoryTests` — 5 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `EveryDoBlockOfEveryMigrationIsInTheClassifiedInventory`                       | Fact | Every do block of every migration is in the classified inventory.                             |
| `NoDoBlockBodyFailsToParseAsPlpgsql`                                           | Fact | No do block body fails to parse as plpgsql.                                                   |
| `TheInventoryNamesEachBodyKindWithItsCount`                                    | Fact | The inventory names each body kind with its count.                                            |
| `EveryDoBlockThatCommentsAColumnOrATableIsDynamicBecauseTheCommentIsFormatted` | Fact | Every do block that comments a column or a table is dynamic because the comment is formatted. |
| `TheCommentsReachedThroughDoBlocksAreCountedSeparatelyFromTheLiteralOnes`      | Fact | The comments reached through do blocks are counted separately from the literal ones.          |

### MigrationDiscoveryTests

`Jube.Test.Schema.Recording.MigrationDiscoveryTests` — 6 tests. Category: Unit.

| Test                                                               | Kind | Verifies                                                                      |
|--------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `EveryMigrationInTheAssemblyIsRecordedExactlyOnce`                 | Fact | Every migration in the assembly is recorded exactly once.                     |
| `MigrationsAreRecordedInStrictlyAscendingVersionOrder`             | Fact | Migrations are recorded in strictly ascending version order.                  |
| `TheRecordedVersionsEqualTheVersionsTheRunnerOwnDiscoveryFinds`    | Fact | The recorded versions equal the versions the runner own discovery finds.      |
| `AMigrationAddedLaterIsPickedUpWithoutAnyRegistration`             | Fact | A migration added later is picked up without any registration.                |
| `ATypeWithoutTheMigrationAttributeOrAnAbstractTypeIsNotDiscovered` | Fact | A type without the migration attribute or an abstract type is not discovered. |
| `TheDataOnlyRegistryNamesOnlyMigrationsThatExist`                  | Fact | The data only registry names only migrations that exist.                      |

### NoConnectionTests

`Jube.Test.Schema.Recording.NoConnectionTests` — 6 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                           |
|--------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `EveryQuestionTheRunnerCanAskTheDatabaseIsRefusedWithATypedException`    | Fact | Every question the runner can ask the database is refused with a typed exception.  |
| `TheProcessorRefusesEveryMemberOfTheRunnersSchemaQueryInterface`         | Fact | The processor refuses every member of the runners schema query interface.          |
| `TheProcessorHasNoConnectionString`                                      | Fact | The processor has no connection string.                                            |
| `RecordingTheWholeAssemblyAttemptsNoSocketConnectionAndNoNameResolution` | Fact | Recording the whole assembly attempts no socket connection and no name resolution. |
| `TheDetectorSeesARealConnectionAttemptOnTheSameThread`                   | Fact | The detector sees a real connection attempt on the same thread.                    |
| `NoMigrationReceivesARealCacheServiceOrEnvironment`                      | Fact | No migration receives a real cache service or environment.                         |

### RealMigrationClassificationTests

`Jube.Test.Schema.Recording.RealMigrationClassificationTests` — 7 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                             |
|---------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------|
| `TheMigrationsThatCannotBeRecordedInFullAreExactlyTheKnownList`           | Fact | The migrations that cannot be recorded in full are exactly the known list.           |
| `EveryMigrationThatRunsAConnectionDelegateIsDescribedWithItsSchemaEffect` | Fact | Every migration that runs a connection delegate is described with its schema effect. |
| `TheRecordedPartsOfAPartiallyRecordedMigrationAreKeptAndNeverEmpty`       | Fact | The recorded parts of a partially recorded migration are kept and never empty.       |
| `ADataOnlyMigrationIsNeverInstantiatedAndRecordsNothing`                  | Fact | A data only migration is never instantiated and records nothing.                     |
| `EveryMigrationDeclaredWithoutATransactionIsObserved`                     | Fact | Every migration declared without a transaction is observed.                          |
| `EveryMigrationThatTakesTheCacheServiceIsObserved`                        | Fact | Every migration that takes the cache service is observed.                            |
| `TheRecordedCountsAreEveryMigrationAndAreBrokenDownByStatus`              | Fact | The recorded counts are every migration and are broken down by status.               |

### RecordedSchemaMatchesMigratedCatalogueTests

`Jube.Test.Schema.Recording.RecordedSchemaMatchesMigratedCatalogueTests` — 1 test. Category: Service.

| Test                                                                                                    | Kind | Verifies                                                                                                           |
|---------------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------|
| `EverySimpleTableTheRecordedSqlCreatesHasTheColumnsOrderNullabilityAndTypesTheMigratedDatabaseHasAsync` | Fact | Every simple table the recorded sql creates has the columns order nullability and types the migrated database has. |

### RecordedStatementParsingTests

`Jube.Test.Schema.Recording.RecordedStatementParsingTests` — 7 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                    |
|---------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `EveryRecordedStatementParsesOrIsOnTheAssertedListOfKnownUnparseableStatements` | Fact | Every recorded statement parses or is on the asserted list of known unparseable statements. |
| `EveryEntryOnTheKnownUnparseableListStillFails`                                 | Fact | Every entry on the known unparseable list still fails.                                      |
| `EveryRecordedTextProducesAtLeastOneParsedStatement`                            | Fact | Every recorded text produces at least one parsed statement.                                 |
| `TheStatementsByKindAddUpToTheParsedStatements`                                 | Fact | The statements by kind add up to the parsed statements.                                     |
| `EveryCommentOnATableOrAColumnArrivesAsALiteralStatementOrInsideADoBlock`       | Fact | Every comment on a table or a column arrives as a literal statement or inside a do block.   |
| `TemporaryFunctionsAreSeparatedFromPermanentFunctions`                          | Fact | Temporary functions are separated from permanent functions.                                 |
| `TheReportIsRenderedForTheRecord`                                               | Fact | The report is rendered for the record.                                                      |

### RecordingDeterminismTests

`Jube.Test.Schema.Recording.RecordingDeterminismTests` — 5 tests. Category: Unit.

| Test                                                             | Kind | Verifies                                                                 |
|------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `TwoRecordingsOfTheWholeAssemblyAreByteForByteIdentical`         | Fact | Two recordings of the whole assembly are byte for byte identical.        |
| `EveryStatementThatDiffersBetweenTwoRecordingsIsFlaggedVolatile` | Fact | Every statement that differs between two recordings is flagged volatile. |
| `OnlyDataStatementsAreEverVolatileNeverSchemaStatements`         | Fact | Only data statements are ever volatile never schema statements.          |
| `AVolatileStatementIsRenderedAsAPlaceholderInTheStableForm`      | Fact | A volatile statement is rendered as a placeholder in the stable form.    |
| `NoMigrationChangesItsNumberOfStatementsBetweenRecordings`       | Fact | No migration changes its number of statements between recordings.        |

### SyntheticConstructRecordingTests

`Jube.Test.Schema.Recording.SyntheticConstructRecordingTests` — 24 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                  |
|-------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `EverySyntheticMigrationIsRecordedOnceInVersionOrder`                                     | Fact | Every synthetic migration is recorded once in version order.                                              |
| `CreateTableAndForeignKeyAreRenderedByTheFluentMigratorPostgresGenerator`                 | Fact | Create table and foreign key are rendered by the fluent migrator postgres generator.                      |
| `AlterAddDropRenameAndDeleteAreRecordedInOrderWithoutEmptyStatements`                     | Fact | Alter add drop rename and delete are recorded in order without empty statements.                          |
| `PlainUniquePartialAndExpressionIndexesAreAllRecorded`                                    | Fact | Plain unique partial and expression indexes are all recorded.                                             |
| `LiteralCommentsOnATableAndAColumnAreRecordedAndClassified`                               | Fact | Literal comments on a table and a column are recorded and classified.                                     |
| `ALiteralExecuteSqlTextWithTwoStatementsIsOneRecordedTextAndTwoParsedStatements`          | Fact | A literal execute sql text with two statements is one recorded text and two parsed statements.            |
| `AnEmbeddedScriptIsRecordedWithItsOrigin`                                                 | Fact | An embedded script is recorded with its origin.                                                           |
| `AScriptFileIsRecordedWithItsOrigin`                                                      | Fact | A script file is recorded with its origin.                                                                |
| `AConnectionDelegateIsClassifiedNeverInvokedAndTheStatementsAroundItAreKept`              | Fact | A connection delegate is classified never invoked and the statements around it are kept.                  |
| `AnIfDatabaseBranchIsDecidedStaticallyForPostgresAndTheOtherBranchIsNotRecorded`          | Fact | An if database branch is decided statically for postgres and the other branch is not recorded.            |
| `ASchemaQueryIsClassifiedAndTheStatementsBeforeItAreKept`                                 | Fact | A schema query is classified and the statements before it are kept.                                       |
| `AnExceptionInUpIsClassifiedWithItsTypeAndTheStatementsBeforeItAreKept`                   | Fact | An exception in up is classified with its type and the statements before it are kept.                     |
| `ARealCacheServiceIsNeverAvailableSoRedisWorkIsClassifiedAsAFailureNotPerformed`          | Fact | A real cache service is never available so redis work is classified as a failure not performed.           |
| `AnInvalidExpressionIsClassifiedAsAValidationFailure`                                     | Fact | An invalid expression is classified as a validation failure.                                              |
| `TheStubEnvironmentOffersOnlyAFixedPasswordHashingKeyAndNoConnectionString`               | Fact | The stub environment offers only a fixed password hashing key and no connection string.                   |
| `ATransactionlessMigrationIsObservedAndItsConcurrentIndexIsRecorded`                      | Fact | A transactionless migration is observed and its concurrent index is recorded.                             |
| `AGeneratedValueMakesOnlyThatStatementVolatile`                                           | Fact | A generated value makes only that statement volatile.                                                     |
| `ADoBlockIsParsedAsOneOpaqueStatementAndItsBodyIsClassified`                              | Fact | A do block is parsed as one opaque statement and its body is classified.                                  |
| `AGuardedDynamicCommentIsCountedAsOneCommentOutsideAnyLoop`                               | Fact | A guarded dynamic comment is counted as one comment outside any loop.                                     |
| `ALoopOverTheCatalogueThatCommentsIsFlaggedAsALoopWhoseCommentsCannotBeCountedStatically` | Fact | A loop over the catalogue that comments is flagged as a loop whose comments cannot be counted statically. |
| `ALiteralDdlBodyIsNeitherDynamicNorLooped`                                                | Fact | A literal ddl body is neither dynamic nor looped.                                                         |
| `ADataBodyAndARaiseOnlyBodyCarryNoSchemaDdl`                                              | Fact | A data body and a raise only body carry no schema ddl.                                                    |
| `ATextThatDoesNotParseIsReportedByMigrationAndNeverDropped`                               | Fact | A text that does not parse is reported by migration and never dropped.                                    |
| `ARecordedStatementTextIsNeverEmpty`                                                      | Fact | A recorded statement text is never empty.                                                                 |

## Folding the recorded migrations into a schema description

Tests of the fold in `Jube.Schema`, step 1 of the schema constitution. The fold applies the parsed statements of every
migration, in version order, to an immutable description of relations, columns, constraints, indexes, comments,
extensions and schemas. Every statement is accounted for: applied, without schema effect, a DO block evaluated in place
(see the next section), or an explicit unhandled entry naming the migration and the statement. The unit tests use
synthetic histories; the real-migration tests pin the unhandled list at none; the Service test compares the fold with
the migrated test database read-only and groups every difference by cause.

### AlterColumnFoldTests

`Jube.Test.Schema.Fold.AlterColumnFoldTests` — 6 tests. Category: Unit.

| Test                                                      | Kind | Verifies                                                             |
|-----------------------------------------------------------|------|----------------------------------------------------------------------|
| `ChangingTheTypeOfAColumnReplacesItsTypeAndKeepsItsPlace` | Fact | Changing the type of a column replaces its type and keeps its place. |
| `SettingAndDroppingADefaultIsTrackedInOrder`              | Fact | Setting and dropping a default is tracked in order.                  |
| `SettingAndDroppingNotNullFlipsNullability`               | Fact | Setting and dropping not null flips nullability.                     |
| `IdentityCanBeAddedChangedAndDropped`                     | Fact | Identity can be added changed and dropped.                           |
| `AlteringAMissingColumnIsReportedAndLeavesTheTableAlone`  | Fact | Altering a missing column is reported and leaves the table alone.    |
| `SeveralCommandsInOneAlterTableApplyInOrder`              | Fact | Several commands in one alter table apply in order.                  |

### AlterTableStructureFoldTests

`Jube.Test.Schema.Fold.AlterTableStructureFoldTests` — 8 tests. Category: Unit.

| Test                                                                               | Kind | Verifies                                                                                          |
|------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `AColumnAddedLaterIsLastInOrder`                                                   | Fact | A column added later is last in order.                                                            |
| `AddColumnIfNotExistsOnAnExistingColumnChangesNothingAndAPlainDuplicateIsReported` | Fact | Add column if not exists on an existing column changes nothing and a plain duplicate is reported. |
| `AColumnAddedWithAReferencesClauseGetsItsForeignKey`                               | Fact | A column added with a references clause gets its foreign key.                                     |
| `DroppingAColumnRemovesItsCommentIndexesAndConstraintsIncludingMultiColumnOnes`    | Fact | Dropping a column removes its comment indexes and constraints including multi column ones.        |
| `DroppingAColumnThatAnotherTablesForeignKeyReferencesDropsThatKey`                 | Fact | Dropping a column that another tables foreign key references drops that key.                      |
| `DropColumnIfExistsOnAMissingColumnChangesNothingAndAPlainOneIsReported`           | Fact | Drop column if exists on a missing column changes nothing and a plain one is reported.            |
| `AnAlterTableOnAMissingTableIsReportedUnlessIfExists`                              | Fact | An alter table on a missing table is reported unless if exists.                                   |
| `AnAlterCommandTheFoldDoesNotModelIsReportedWithItsSubtype`                        | Fact | An alter command the fold does not model is reported with its subtype.                            |

### ArchiveKeyUpgradeFoldTests

`Jube.Test.Schema.Fold.ArchiveKeyUpgradeFoldTests` — 6 tests. Category: Unit.

| Test                                                                            | Kind   | Verifies                                                                                                   |
|---------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------|
| `TheUpgradeMigrationRecordsTheDdlOfItsWorkerFromTheOneListTheWorkerExecutes`    | Fact   | The upgrade migration records the ddl of its worker from the one list the worker executes.                 |
| `TheArchiveKeyReindexTableIsDescribedWithItsKeyIndexesAndComments`              | Fact   | The archive key reindex table is described with its key indexes and comments.                              |
| `TheUniqueArchiveKeyIndexIsPartialAndNoEarlierRequestIndexIsBuilt`              | Fact   | The unique archive key index is partial and no earlier request index is built.                             |
| `EveryArchiveKeyLookupIndexKeepsTheEarlierOneAndGainsALiveRowsOneUnderANewName` | Fact   | Every archive key lookup index keeps the earlier one and gains one filtered on live rows under a new name. |
| `AnIndexThatAnUpgradedInstallationAlreadyHasIsStillThereAfterTheUpgrade`        | Theory | An index that an upgraded installation already has is still there after the upgrade.                       |
| `NoStatementOfTheUpgradeWorkerDropsAnIndex`                                     | Fact   | No statement of the upgrade worker drops an index.                                                         |

### CanonicalSchemaSerialiserTests

`Jube.Test.Schema.Fold.CanonicalSchemaSerialiserTests` — 6 tests. Category: Unit.

| Test                                                          | Kind | Verifies                                                               |
|---------------------------------------------------------------|------|------------------------------------------------------------------------|
| `TwoFoldsOfTheSameHistoryAreByteIdenticalInCanonicalForm`     | Fact | Two folds of the same history are byte identical in canonical form.    |
| `RelationsAreOrderedByNameAndNotByCreation`                   | Fact | Relations are ordered by name and not by creation.                     |
| `TheCanonicalFormSaysEveryFactOfARelationOnItsOwnLine`        | Fact | The canonical form says every fact of a relation on its own line.      |
| `ConstraintsIndexesAndMultiLineCommentsAreEscapedOntoOneLine` | Fact | Constraints indexes and multi line comments are escaped onto one line. |
| `ADifferentHistoryGivesADifferentCanonicalForm`               | Fact | A different history gives a different canonical form.                  |
| `SchemasExtensionsAndDiagnosticsAreSerialisedToo`             | Fact | Schemas extensions and diagnostics are serialised too.                 |

### CatalogueSnapshotFolderTests

`Jube.Test.Schema.Fold.CatalogueSnapshotFolderTests` — 3 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                                                       |
|-----------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------|
| `ADatabaseInTheJubeSchemaFoldsToTheSameDescriptionAsOneInPublic`                  | Fact | A catalogue read from a database that holds the application in `jube` folds to the same description as one read from `public`. |
| `ACatalogueSnapshotFoldsToTheDescriptionTheSameFactsWouldHaveGivenFromMigrations` | Fact | A catalogue snapshot folds to the description the same facts would have given from migrations.                                 |
| `AnIndexTheCatalogueHasAndTheMigrationsLackIsADifference`                         | Fact | An index the catalogue has and the migrations lack is a difference.                                                            |

### CommentFoldTests

`Jube.Test.Schema.Fold.CommentFoldTests` — 8 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                               |
|-------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `ATableAndAColumnCommentAreKept`                                        | Fact | A table and a column comment are kept.                                                 |
| `ACommentSetTwiceKeepsTheLastAndNullClearsIt`                           | Fact | A comment set twice keeps the last and null clears it.                                 |
| `ACommentOnAColumnLaterDroppedIsGoneAndOneOnTheDroppedColumnIsReported` | Fact | A comment on a column later dropped is gone and one on the dropped column is reported. |
| `ACommentWithQuotesAndNewlinesIsKeptExactly`                            | Fact | A comment with quotes and newlines is kept exactly.                                    |
| `ACommentOnAnIndexIsKept`                                               | Fact | A comment on an index is kept.                                                         |
| `ACommentOnAMissingTableColumnOrIndexIsReported`                        | Fact | A comment on a missing table column or index is reported.                              |
| `ACommentOnAnObjectKindTheFoldDoesNotModelIsReportedByKind`             | Fact | A comment on an object kind the fold does not model is reported by kind.               |
| `SeveralCommentsInOneRecordedTextAreAllApplied`                         | Fact | Several comments in one recorded text are all applied.                                 |

### ConstraintFoldTests

`Jube.Test.Schema.Fold.ConstraintFoldTests` — 11 tests. Category: Unit.

| Test                                                                                      | Kind | Verifies                                                                                                 |
|-------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `APrimaryKeyAppearsAsAConstraintAndAsItsOwnUniqueIndexAndMakesTheColumnNotNull`           | Fact | A primary key appears as a constraint and as its own unique index and makes the column not null.         |
| `AColumnLevelPrimaryKeyAndAnAlterTableOneFoldTheSameWay`                                  | Fact | A column level primary key and an alter table one fold the same way.                                     |
| `AUniqueConstraintAppearsAsAUniqueIndexNamedForTheConstraint`                             | Fact | A unique constraint appears as a unique index named for the constraint.                                  |
| `AnUnnamedConstraintGetsTheNamePostgresChooses`                                           | Fact | An unnamed constraint gets the name postgres chooses.                                                    |
| `AForeignKeyKeepsItsReferencedTableColumnsAndDeleteBehaviour`                             | Fact | A foreign key keeps its referenced table columns and delete behaviour.                                   |
| `AForeignKeyWithoutReferencedColumnsResolvesToThePrimaryKeyOfTheTarget`                   | Fact | A foreign key without referenced columns resolves to the primary key of the target.                      |
| `ACheckConstraintKeepsItsExpressionAndTheColumnsItReads`                                  | Fact | A check constraint keeps its expression and the columns it reads.                                        |
| `ANotValidConstraintIsMarkedUntilItIsValidated`                                           | Fact | A not valid constraint is marked until it is validated.                                                  |
| `DroppingAConstraintRemovesItsBackingIndexAndDroppingAMissingOneIsReportedUnlessIfExists` | Fact | Dropping a constraint removes its backing index and dropping a missing one is reported unless if exists. |
| `AConstraintOnAMissingColumnIsReportedAndNotAdded`                                        | Fact | A constraint on a missing column is reported and not added.                                              |
| `ADuplicateConstraintNameIsReported`                                                      | Fact | A duplicate constraint name is reported.                                                                 |

### CreateTableFoldTests

`Jube.Test.Schema.Fold.CreateTableFoldTests` — 11 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `ATableKeepsItsColumnsInDeclaredOrderWithTheirExactTypes`                      | Fact | A table keeps its columns in declared order with their exact types.                           |
| `ShortAndCatalogueSpellingsOfATypeFoldToTheSameCanonicalType`                  | Fact | Short and catalogue spellings of a type fold to the same canonical type.                      |
| `NullabilityDefaultsAndIdentityAreRecordedPerColumn`                           | Fact | Nullability defaults and identity are recorded per column.                                    |
| `ASerialColumnBecomesAnIntegerWithANextvalDefaultAndIsNotNull`                 | Fact | A serial column becomes an integer with a nextval default and is not null.                    |
| `TheDefaultSchemaIsPublicAndAnExplicitSchemaIsKept`                            | Fact | The default schema is public and an explicit schema is kept.                                  |
| `QuotedIdentifiersKeepTheirCaseAndUnquotedOnesFoldToLowerCase`                 | Fact | Quoted identifiers keep their case and unquoted ones fold to lower case.                      |
| `CreateTableIfNotExistsOnAnExistingTableChangesNothing`                        | Fact | Create table if not exists on an existing table changes nothing.                              |
| `CreatingATableThatExistsWithoutIfNotExistsIsReportedAndKeepsTheFirst`         | Fact | Creating a table that exists without if not exists is reported and keeps the first.           |
| `ATemporaryTableAndTheStatementsThatTouchItAreNotDescribed`                    | Fact | A temporary table and the statements that touch it are not described.                         |
| `StorageOptionsAreKept`                                                        | Fact | Storage options are kept.                                                                     |
| `AnUnsupportedTableFormIsReportedByTheTypeOfConstructAndTheTableIsNotInvented` | Fact | An unsupported table form is reported by the type of construct and the table is not invented. |

### DoBlockPendingFoldTests

`Jube.Test.Schema.Fold.DoBlockPendingFoldTests` — 3 tests. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                     |
|---------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `ADoBlockIsPassedOverAndRecordedAsAPendingInputWithItsFeaturesAndBody`          | Fact | A do block is passed over and recorded as a pending input with its features and body.        |
| `ABlockThatChangesTheSchemaLeavesLaterStatementsOnItsObjectsUnhandledNotSilent` | Fact | A block that changes the schema leaves later statements on its objects unhandled not silent. |
| `StatementsDerivedFromABlockCanBeAppliedToTheSameFoldAtTheBlocksPlace`          | Fact | Statements derived from a block can be applied to the same fold at the blocks place.         |

### DropTableFoldTests

`Jube.Test.Schema.Fold.DropTableFoldTests` — 6 tests. Category: Unit.

| Test                                                   | Kind | Verifies                                                         |
|--------------------------------------------------------|------|------------------------------------------------------------------|
| `DroppingATableRemovesItWithItsCommentsIndexesAndKeys` | Fact | Dropping a table removes it with its comments indexes and keys.  |
| `ATableDroppedAndRecreatedCarriesNothingOfTheOldOne`   | Fact | A table dropped and recreated carries nothing of the old one.    |
| `DroppingATableDropsTheForeignKeysOtherTablesHaveToIt` | Fact | Dropping a table drops the foreign keys other tables have to it. |
| `DroppingAMissingTableIsReportedUnlessIfExists`        | Fact | Dropping a missing table is reported unless if exists.           |
| `SeveralTablesInOneDropAreAllDropped`                  | Fact | Several tables in one drop are all dropped.                      |
| `DroppingAPartitionedTableDropsItsPartitions`          | Fact | Dropping a partitioned table drops its partitions.               |

### ExistenceOracleTests

`Jube.Test.Schema.Fold.ExistenceOracleTests` — 4 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `WithoutAnOracleAMigrationThatAsksWhetherATableExistsIsNotRecorded`            | Fact | Without an oracle a migration that asks whether a table exists is not recorded.              |
| `WithTheFoldAsOracleAGuardedCreateIsAnsweredFromTheStateEarlierMigrationsLeft` | Fact | With the fold as oracle a guarded create is answered from the state earlier migrations left. |
| `EveryKindOfQuestionIsAnsweredTruthfullyFromTheFoldedState`                    | Fact | Every kind of question is answered truthfully from the folded state.                         |
| `ARecordingWithTheOracleIsStableBetweenRuns`                                   | Fact | A recording with the oracle is stable between runs.                                          |

### ExpressionNormaliserTests

`Jube.Test.Schema.Fold.ExpressionNormaliserTests` — 3 tests. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                                    |
|--------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------|
| `TheSourceSpellingAndTheCatalogueSpellingOfAnExpressionNormaliseToTheSameForm` | Theory | The source spelling and the catalogue spelling of an expression normalise to the same form. |
| `ExpressionsThatMeanDifferentThingsStayDifferent`                              | Theory | Expressions that mean different things stay different.                                      |
| `EmptyAndUnparseableInputIsNormalisedWithoutThrowing`                          | Fact   | Empty and unparseable input is normalised without throwing.                                 |

### ExtensionAndSchemaFoldTests

`Jube.Test.Schema.Fold.ExtensionAndSchemaFoldTests` — 3 tests. Category: Unit.

| Test                                                   | Kind | Verifies                                                       |
|--------------------------------------------------------|------|----------------------------------------------------------------|
| `ExtensionsAreRecordedOnceInOrderAndDropped`           | Fact | Extensions are recorded once in order and dropped.             |
| `ASchemaIsRecordedAndDroppingItDropsItsRelations`      | Fact | A schema is recorded and dropping it drops its relations.      |
| `CreatingAnExistingSchemaWithoutIfNotExistsIsReported` | Fact | Creating an existing schema without if not exists is reported. |

### FoldMatchesMigratedCatalogueTests

`Jube.Test.Schema.Fold.FoldMatchesMigratedCatalogueTests` — 2 tests. Category: Service.

| Test                                                                                                      | Kind | Verifies                                                                                                                 |
|-----------------------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------|
| `EveryDifferenceBetweenTheFoldAndTheLiveCatalogueIsExplainedByACauseAndTheExpectedSetIsPinnedAsync`       | Fact | Every difference between the fold and the live catalogue is explained by a cause and the expected set is pinned.         |
| `EveryRelationTheFoldDescribesIsOneOfTheseAndNothingTheDatabaseHasIsMissingFromTheFoldWithoutACauseAsync` | Fact | Every relation the fold describes is one of these and nothing the database has is missing from the fold without a cause. |

### IndexFoldTests

`Jube.Test.Schema.Fold.IndexFoldTests` — 12 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                           |
|-------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `APlainIndexKeepsItsNameMethodAndColumnsInOrder`                                    | Fact | A plain index keeps its name method and columns in order.                                          |
| `AUniqueIndexIsUnique`                                                              | Fact | A unique index is unique.                                                                          |
| `APartialIndexKeepsItsPredicateAndAnExpressionIndexItsExpression`                   | Fact | A partial index keeps its predicate and an expression index its expression.                        |
| `TheAccessMethodOperatorClassAndIncludedColumnsAreKept`                             | Fact | The access method operator class and included columns are kept.                                    |
| `DescendingAndNullsOrderingAreRecordedWithPostgresDefaults`                         | Fact | Descending and nulls ordering are recorded with postgres defaults.                                 |
| `ConcurrentlyAndIfNotExistsAreAcceptedAndIfNotExistsOnAnExistingNameChangesNothing` | Fact | Concurrently and if not exists are accepted and if not exists on an existing name changes nothing. |
| `AnIndexCreatedThenDroppedIsAbsentAndOneRecreatedKeepsTheNewDefinition`             | Fact | An index created then dropped is absent and one recreated keeps the new definition.                |
| `DroppingAMissingIndexIsReportedUnlessIfExists`                                     | Fact | Dropping a missing index is reported unless if exists.                                             |
| `DroppingSeveralIndexesInOneStatementDropsThemAll`                                  | Fact | Dropping several indexes in one statement drops them all.                                          |
| `AnIndexWithoutANameGetsThePostgresChosenName`                                      | Fact | An index without a name gets the postgres chosen name.                                             |
| `AnIndexOnAMissingTableOrColumnIsReportedAndNotAdded`                               | Fact | An index on a missing table or column is reported and not added.                                   |
| `AnIndexWithStorageOptionsIsReportedAsUnsupported`                                  | Fact | An index with storage options is reported as unsupported.                                          |

### NoSchemaEffectFoldTests

`Jube.Test.Schema.Fold.NoSchemaEffectFoldTests` — 3 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                        |
|-----------------------------------------------------------------------|--------|---------------------------------------------------------------------------------|
| `StatementsThatNeverChangeTheDescribedSchemaAreCountedAndNotReported` | Theory | Statements that never change the described schema are counted and not reported. |
| `EveryStatementIsAccountedForInTheCountsByOutcome`                    | Fact   | Every statement is accounted for in the counts by outcome.                      |
| `AnIfNotExistsThatFindsTheObjectIsCountedAsAlreadySatisfied`          | Fact   | An if not exists that finds the object is counted as already satisfied.         |

### PartitionFoldTests

`Jube.Test.Schema.Fold.PartitionFoldTests` — 3 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                                     |
|-----------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `APartitionedTableIsMarkedWithItsKeyAndAChildIsRecordedAsAChildOfItsParent` | Fact | A partitioned table is marked with its key and a child is recorded as a child of its parent. |
| `ARangePartitionKeepsItsBounds`                                             | Fact | A range partition keeps its bounds.                                                          |
| `AnIndexOnAPartitionIsKeptOnThePartition`                                   | Fact | An index on a partition is kept on the partition.                                            |

### RealMigrationFoldTests

`Jube.Test.Schema.Fold.RealMigrationFoldTests` — 11 tests. Category: Unit.

| Test                                                                                                                   | Kind | Verifies                                                                                                                                      |
|------------------------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------|
| `NoStatementOfTheRealMigrationsIsLeftUnhandledNowThatTheDoBlocksAreEvaluatedInPlace`                                   | Fact | No statement of the real migrations is left unhandled now that the do blocks are evaluated in place.                                          |
| `EveryStatementTheMigrationsRecordedIsAccountedForExactlyOnceByOutcome`                                                | Fact | Every statement the migrations recorded is accounted for exactly once by outcome.                                                             |
| `EveryDoBlockHasExactlyOneResolutionAndNoneIsPending`                                                                  | Fact | Every do block has exactly one resolution and none is pending.                                                                                |
| `NoStatementThatChangesBetweenRecordingsChangesTheSchema`                                                              | Fact | No statement that changes between recordings changes the schema.                                                                              |
| `TheRealFoldReachesTheSizeOfTheRealSchema`                                                                             | Fact | The real fold reaches the size of the real schema.                                                                                            |
| `EveryRelationHasAColumnAndEveryConstraintAndIndexNamesColumnsThatExist`                                               | Fact | Every relation has a column and every constraint and index names columns that exist.                                                          |
| `IndexNamesAreUniqueAcrossTheWholeSchema`                                                                              | Fact | Index names are unique across the whole schema.                                                                                               |
| `EveryForeignKeyPointsAtARelationAndColumnsThatExist`                                                                  | Fact | Every foreign key points at a relation and columns that exist.                                                                                |
| `TwoFoldsOfTheRealMigrationsAreByteIdenticalInCanonicalForm`                                                           | Fact | Two folds of the real migrations are byte identical in canonical form.                                                                        |
| `AFoldOfOnlyTheMigrationsUpToAVersionIsAPrefixOfTheFoldOfAll`                                                          | Fact | A fold of only the migrations up to a version is a prefix of the fold of all.                                                                 |
| `TheMigrationThatGuardsItsCreateWithAnExistenceCheckIsRecordedAndItsTableIsDescribedOnceTheGuardIsAnsweredFromTheFold` | Fact | The migration that guards its create with an existence check is recorded and its table is described once the guard is answered from the fold. |

### RenameFoldTests

`Jube.Test.Schema.Fold.RenameFoldTests` — 8 tests. Category: Unit.

| Test                                                                                   | Kind | Verifies                                                                                             |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `RenamingATableCarriesItsColumnsCommentsIndexesAndKeys`                                | Fact | Renaming a table carries its columns comments indexes and keys.                                      |
| `RenamingATableUpdatesTheForeignKeysThatReferenceIt`                                   | Fact | Renaming a table updates the foreign keys that reference it.                                         |
| `ACommentAfterARenameLandsOnTheNewNameAndOneOnTheOldNameIsReported`                    | Fact | A comment after a rename lands on the new name and one on the old name is reported.                  |
| `RenamingAColumnCarriesItsCommentAndRewritesIndexesConstraintsAndForeignKeysThatUseIt` | Fact | Renaming a column carries its comment and rewrites indexes constraints and foreign keys that use it. |
| `RenamingALowerCaseColumnRewritesTheUnquotedUseInAnExpressionButNotInALiteral`         | Fact | Renaming a lower case column rewrites the unquoted use in an expression but not in a literal.        |
| `RenamingAnIndexAndAConstraintFollowEachOther`                                         | Fact | Renaming an index and a constraint follow each other.                                                |
| `RenamingAMissingConstraintOrASchemaIsReportedByKind`                                  | Fact | Renaming a missing constraint or a schema is reported by kind.                                       |
| `RenamingToANameInUseIsReported`                                                       | Fact | Renaming to a name in use is reported.                                                               |

### SchemaComparerTests

`Jube.Test.Schema.Fold.SchemaComparerTests` — 10 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                            |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `IdenticalHistoriesDifferInNothing`                                                 | Fact | Identical histories differ in nothing.                                                              |
| `SpellingDifferencesInExpressionsAreNotDifferences`                                 | Fact | Spelling differences in expressions are not differences.                                            |
| `AMissingAndAnExtraRelationAreReportedFromBothSides`                                | Fact | A missing and an extra relation are reported from both sides.                                       |
| `ColumnFactsAreComparedOnePerFacet`                                                 | Fact | Column facts are compared one per facet.                                                            |
| `AColumnOrderDifferenceIsReportedOnce`                                              | Fact | A column order difference is reported once.                                                         |
| `CommentsConstraintsAndIndexesAreCompared`                                          | Fact | Comments constraints and indexes are compared.                                                      |
| `AnIndexOnlyOneSideHasAndAConstraintOnlyOneSideHasAreReportedAsPresenceDifferences` | Fact | An index only one side has and a constraint only one side has are reported as presence differences. |
| `TheKeyOfADifferenceIsStableAndNamesTheFacetTheRelationAndTheSubject`               | Fact | The key of a difference is stable and names the facet the relation and the subject.                 |
| `SchemasAndExtensionsAreComparedAsSets`                                             | Fact | Schemas and extensions are compared as sets.                                                        |
| `PartitionsAreComparedByParentAndBoundOnly`                                         | Fact | Partitions are compared by parent and bound only.                                                   |

### UnhandledStatementFoldTests

`Jube.Test.Schema.Fold.UnhandledStatementFoldTests` — 5 tests. Category: Unit.

| Test                                                                                     | Kind | Verifies                                                                                              |
|------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `AnUnhandledStatementNamesTheMigrationTheStatementAndWhyAndTheFoldGoesOn`                | Fact | An unhandled statement names the migration the statement and why and the fold goes on.                |
| `AStatementPositionInsideOneRecordedTextIsReported`                                      | Fact | A statement position inside one recorded text is reported.                                            |
| `StatementKindsTheFoldDoesNotModelAreReportedByNodeType`                                 | Fact | Statement kinds the fold does not model are reported by node type.                                    |
| `TextThatDoesNotParseIsReportedAsUnparseableAndNeverThrows`                              | Fact | Text that does not parse is reported as unparseable and never throws.                                 |
| `AnythingAnUnhandledStatementWouldHaveCreatedLeadsToFurtherUnhandledEntriesNotToSilence` | Fact | Anything an unhandled statement would have created leads to further unhandled entries not to silence. |

## Constituting the schema pages and guarding the schema

Tests of the last stage of step 1 of the schema constitution, which turns the folded description into the checked-in
pages under `docs/Schema`. A reader joins each described relation to the mapped class in `Jube.Data/Poco` by reflection,
with no database, and reports the relations that have no class and no reasoned exclusion, the classes that map no table,
the column differences and the associations whose keys do not exist; the denied flag of each relation is read from
`PostgresSqlValidator`. The renderer writes one page per table, one per area and an overview, with the table definition
as SQL; a round trip folds the SQL of every page back into a description and proves it equals the description the pages
were rendered from. `--schema-constitute` and `--schema-check` write or check the pages before the web host is built,
and the staleness test fails when the committed pages differ from what the migrations and classes constitute. The guard
compares the constituted description with the live catalogue of a migrated database; it is a test and never a build
dependency.

### SchemaConstitutionGenerationTests

`Jube.Test.App.Schema.SchemaConstitutionGenerationTests` — 10 tests. Category: Unit.

| Test                                                                                       | Kind   | Verifies                                                                                                     |
|--------------------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------|
| `OnlyTheTwoSchemaFlagsTakeTheApplicationOutOfServingMode`                                  | Theory | Only the two schema flags take the application out of serving mode.                                          |
| `ARepositoryRootThatIsNotADirectoryIsRefusedWithExitCodeTwo`                               | Fact   | A repository root that is not a directory is refused with exit code two.                                     |
| `GeneratingWritesThePagesUnderDocsSchemaThenReportsThemCurrentTheSecondTime`               | Fact   | Generating writes the pages under docs schema then reports them current the second time.                     |
| `TheBannerNamesThePhaseTimingsAndSaysNoDatabaseIsRead`                                     | Fact   | The banner names the phase timings and says no database is read.                                             |
| `CheckingNeverWritesAndReportsStalePagesAsAWarningInTheFormatMsBuildReadsWithExitCodeZero` | Fact   | Checking never writes and reports stale pages as a warning in the format ms build reads with exit code zero. |
| `StrictCurrentTurnsTheStaleWarningIntoAnErrorWithExitCodeOne`                              | Fact   | Strict current turns the stale warning into an error with exit code one.                                     |
| `WithContinuousIntegrationSetTheGenerateFlagOnlyChecksAndWritesNothing`                    | Fact   | With continuous integration set the generate flag only checks and writes nothing.                            |
| `CheckingSaysCurrentOnlyWhenThePagesMatchAndAHandEditMakesThemStaleAgain`                  | Fact   | Checking says current only when the pages match and a hand edit makes them stale again.                      |
| `AHandWrittenPageAtAGeneratedPathStopsTheRunWithErrorZeroAndExitCodeOne`                   | Fact   | A hand written page at a generated path stops the run with error zero and exit code one.                     |
| `TheApplicationHandlesTheFlagBeforeTheWebHostIsBuiltAndReturnsInsteadOfServing`            | Fact   | The application handles the flag before the web host is built and returns instead of serving.                |

### SchemaPagesStalenessTests

`Jube.Test.App.Schema.SchemaPagesStalenessTests` — 2 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                     |
|----------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `TheSchemaPagesCommittedWithTheTreeAreExactlyWhatTheMappedClassesConstituteNow`  | Fact | The schema pages committed with the tree are exactly what the mapped classes constitute now. |
| `TheTitlesTheNavigationParentsAreResolvedByAreUniqueAcrossTheWholeDocumentation` | Fact | The titles the navigation parents are resolved by are unique across the whole documentation. |

### SchemaConstitutionConventionTests

`Jube.Test.Convention.SchemaConstitutionConventionTests` — 6 tests. Category: Convention. Collection: Database.

| Test                                                                                     | Kind | Verifies                                                                                          |
|------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `TheSchemaConstitutedFromTheMigrationsEqualsTheLiveCatalogueOfAMigratedDatabaseAsync`    | Fact | The schema constituted from the migrations equals the live catalogue of a migrated database.      |
| `OnADatabaseMigratedFromTheTreeNothingIsStaleAndOnlyTheStructuralDifferencesRemainAsync` | Fact | On a database migrated from the tree nothing is stale and only the structural differences remain. |
| `AnExtraColumnInTheLiveCatalogueIsReportedAsUnexplainedAsync`                            | Fact | An extra column in the live catalogue is reported as unexplained.                                 |
| `AnExtraIndexInTheLiveCatalogueIsReportedAsUnexplainedAsync`                             | Fact | An extra index in the live catalogue is reported as unexplained.                                  |
| `AChangedTableCommentAndAChangedColumnCommentAreReportedAsUnexplainedAsync`              | Fact | A changed table comment and a changed column comment are reported as unexplained.                 |
| `AnExtraTableInTheLiveCatalogueIsReportedAsUnexplainedAsync`                             | Fact | An extra table in the live catalogue is reported as unexplained.                                  |

### PocoReaderTests

`Jube.Test.Schema.Poco.PocoReaderTests` — 5 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                       |
|--------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `EveryClassMarkedAsATableInTheDataAssemblyIsReadOnceWithItsSourceFile`         | Fact | Every class marked as a table in the data assembly is read once with its source file.          |
| `EveryPocoSourceFileNamedByTheReaderExistsInTheRepository`                     | Fact | Every poco source file named by the reader exists in the repository.                           |
| `ATableNameComesFromTheTableAttributeOrTheClassAndIsCutAtSixtyThreeCharacters` | Fact | A table name comes from the table attribute or the class and is cut at sixty three characters. |
| `AnAssociationRecordsItsKeysItsTargetAndWhetherItIsOneOrMany`                  | Fact | An association records its keys its target and whether it is one or many.                      |
| `AnAssociationPropertyThatIsAlsoMarkedAsAColumnIsReported`                     | Fact | An association property that is also marked as a column is reported.                           |

### SchemaPocoJoinTests

`Jube.Test.Schema.Poco.SchemaPocoJoinTests` — 8 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                         |
|--------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `EveryDescribedRelationHasAMappedClassExceptAPartitionChild`             | Fact | Every described relation has a mapped class except a partition child.            |
| `ANewTableWithNoClassIsReportedByName`                                   | Fact | A new table with no class is reported by name.                                   |
| `APartitionChildNeedsNoClassAndIsExplained`                              | Fact | A partition child needs no class and is explained.                               |
| `NoAssociationNamesAColumnOrATableTheMigrationsDoNotCreate`              | Fact | No association names a column or a table the migrations do not create.           |
| `EveryOtherAssociationBecomesAMappedRelationshipBetweenDescribedColumns` | Fact | Every other association becomes a mapped relationship between described columns. |
| `AnAssociationPropertyThatIsAlsoMarkedAsAColumnIsPinned`                 | Fact | An association property that is also marked as a column is pinned.               |
| `TheDeniedFlagOfEveryRelationIsTheValidatorsOwnAnswer`                   | Fact | The denied flag of every relation is the validators own answer.                  |
| `TheValidatorsListOfDeniedRelationsIsNotCopiedIntoTheSchemaLibrary`      | Fact | The validators list of denied relations is not copied into the schema library.   |

### Linq2dbMappingResolutionTests

`Jube.Test.Schema.PocoSchema.Linq2dbMappingResolutionTests` — 6 tests. Category: Unit.

| Test                                                                                          | Kind | Verifies                                                                                                       |
|-----------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------|
| `WithNoAttributeAReferenceTypeCanBeNullAndANonNullableValueTypeCannot`                        | Fact | With no attribute a reference type can be null and a non nullable value type cannot.                           |
| `NotNullAndNullableOverrideTheClrTypeInBothDirectionsWhicheverTypeThePropertyHas`             | Fact | Not null and nullable override the clr type in both directions whichever type the property has.                |
| `PrimaryKeyAndIdentityAreResolvedFromTheirOwnAttributesAndAColumnWithNeitherIsNeither`        | Fact | Primary key and identity are resolved from their own attributes and a column with neither is neither.          |
| `TheOrderPropertyDoesNotReorderTheColumnsOfTheEntityDescriptor`                               | Fact | The order property does not reorder the columns of the entity descriptor.                                      |
| `TheHouseAttributesLeaveEveryColumnOfTheEntityDescriptorAsTheSameFlagsWouldGiveItWithoutThem` | Fact | The house attributes leave every column of the entity descriptor as the same flags would give it without them. |
| `LinqToDbDbTypeIsReadFromColumnOnlyWhichIsWhyTheExactTypeIsNotStatedThatWay`                  | Fact | Linq to db db type is read from column only which is why the exact type is not stated that way.                |

### Linq2dbSchemaAttributeBehaviourTests

`Jube.Test.Schema.PocoSchema.Linq2dbSchemaAttributeBehaviourTests` — 6 tests. Category: Service.

| Test                                                                                                                          | Kind | Verifies                                                                                                                                                  |
|-------------------------------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheHouseAttributesAndLinq2dbOrderAndNullabilityChangeNoWriteStatementAndNoKeyedReadAtRunTime`                                | Fact | The house attributes and linq2db order and nullability change no write statement and no keyed read at run time.                                           |
| `LinqToDbOrderChangesOnlyTheColumnOrderOfCreateTableAndNeverAnInsertUpdateOrSelectStatement`                                  | Fact | Linq to db order changes only the column order of create table and never an insert update or select statement.                                            |
| `LinqToDbNotNullAndNullableChangeNoWriteStatementButChangeHowAComparisonWithANullParameterIsWritten`                          | Fact | Linq to db not null and nullable change no write statement but change how a comparison with a null parameter is written.                                  |
| `LinqToDbDbTypeChangesTheParameterTypeAndTheLiteralsOfBulkCopySoItIsNotUsedAndTheHouseColumnTypeAttributeCarriesTheExactType` | Fact | Linq to db db type changes the parameter type and the literals of bulk copy so it is not used and the house column type attribute carries the exact type. |
| `WithoutPrimaryKeyAndIdentityAnEntityCannotBeUpdatedOrInsertedAndWithThemItCan`                                               | Fact | Without primary key and identity an entity cannot be updated or inserted and with them it can.                                                            |
| `ANotNullDeclarationOnAColumnThatHoldsNullIsNotCheckedWhenReadSoTheFactMustComeFromTheDatabase`                               | Fact | A not null declaration on a column that holds null is not checked when read so the fact must come from the database.                                      |

### PocoIndexKeyTextTests

`Jube.Test.Schema.PocoSchema.PocoIndexKeyTextTests` — 5 tests. Category: Unit.

| Test                                                                                             | Kind | Verifies                                                                                                          |
|--------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `APlainColumnIsItsExactNameWithNoQuotes`                                                         | Fact | A plain column is its exact name with no quotes.                                                                  |
| `DescendingNullsPlacementOperatorClassAndCollationRoundTripInOneFixedOrder`                      | Fact | Descending nulls placement operator class and collation round trip in one fixed order.                            |
| `AnExpressionIsInParenthesesAndMayContainParenthesesAndQuotesOfItsOwn`                           | Fact | An expression is in parentheses and may contain parentheses and quotes of its own.                                |
| `ANameWithASpaceAQuoteOrAParenthesisIsDoubleQuotedWithQuotesDoubled`                             | Fact | A name with a space a quote or a parenthesis is double quoted with quotes doubled.                                |
| `AscAndLowerCaseKeywordsAreAcceptedOnReadingAndAnUnclosedExpressionOrBadNullsPlacementIsRefused` | Fact | Asc and lower case keywords are accepted on reading and an unclosed expression or bad nulls placement is refused. |

### PocoMappingSnapshotTests

`Jube.Test.Schema.PocoSchema.Mapping.PocoMappingSnapshotTests` — 2 tests. Category: Unit.

| Test                                                                                                                               | Kind | Verifies                                                                                                                                                    |
|------------------------------------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheMappingLinq2dbBuildsFromTheClassesIsExactlyTheCheckedInSnapshot`                                                               | Fact | The mapping linq2db builds from the classes is exactly the checked in snapshot.                                                                             |
| `TheMappingDiffersFromTheOneTakenBeforeTheCodeFirstPassOnlyByNullabilityStatedFromTheDatabaseAddedSkipOnWriteColumnsAndNewClasses` | Fact | The mapping differs from the one taken before the code first pass only by nullability stated from the database added skip on write columns and new classes. |

### PocoSchemaEqualityTests

`Jube.Test.Schema.PocoSchema.PocoSchemaEqualityTests` — 5 tests. Category: Unit.

| Test                                                                        | Kind | Verifies                                                                              |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `ThePocoDerivedDescriptionEqualsTheMigrationDerivedDescriptionOnEveryFacet` | Fact | The poco derived description equals the migration derived description on every facet. |
| `EveryPartitionChildTheMigrationsBuildIsStatedByTheClassOfItsParent`        | Fact | Every partition child the migrations build is stated by the class of its parent.      |
| `AFactTheClassStatesDifferentlyFromTheMigrationsIsReportedUnderItsFacet`    | Fact | A fact the class states differently from the migrations is reported under its facet.  |
| `TheAdviceForADifferenceNamesTheClassAndTheExactAttributeTextToWrite`       | Fact | The advice for a difference names the class and the exact attribute text to write.    |
| `TheAttributeTextTheAdviceWritesIsTheTextTheClassesCarryLineForLine`        | Fact | The attribute text the advice writes is the text the classes carry line for line.     |

### PocoOddDatabaseTypeTests

`Jube.Test.Schema.PocoSchema.OddTypes.PocoOddDatabaseTypeTests` — 8 tests. Category: Service.

| Test                                                                                     | Kind   | Verifies                                                                                                                                                       |
|------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AValueTheCodeWritesThroughTheEntityIsStoredAndReadBackUnchangedAsync`                   | Theory | A value the code writes through the entity is stored and read back unchanged, for each of the nineteen columns whose database type and property type disagree. |
| `AFilterOnAColumnHeldAsTextCannotBeComparedWithTheNumberOrDateTheClassHoldsAsync`        | Theory | A filter on a column held as text cannot be compared with the number or date the class holds.                                                                  |
| `TextTheCodeCannotParseMakesTheWholeRowUnreadableAsync`                                  | Theory | Text the code cannot parse makes the whole row unreadable.                                                                                                     |
| `AFractionalValueIsRoundedBeforeItIsStoredInAnIntegerColumnAsync`                        | Theory | A fractional value is rounded before it is stored in an integer column.                                                                                        |
| `AValueBeyondTheIntegerRangeIsRefusedByTheDatabaseAsync`                                 | Theory | A value beyond the integer range is refused by the database.                                                                                                   |
| `ACommaDecimalStoredInTheLatitudeTextIsReadAsAThousandsSeparatorWithoutErrorAsync`       | Fact   | A comma decimal stored in the latitude text is read as a thousands separator without error.                                                                    |
| `AWholeNumberHeldAsDoublePrecisionIsReadAsAnIntegerAndAFractionIsTruncatedAsync`         | Fact   | A whole number held as double precision is read as an integer and a fraction is truncated.                                                                     |
| `ADeletedDateHeldAsTextIsWrittenToTheMicrosecondWithoutAKindAndReadBackUnspecifiedAsync` | Fact   | A deleted date held as text is written to the microsecond without a kind and read back unspecified.                                                            |

### PocoVectorColumnTests

`Jube.Test.Schema.PocoSchema.Vector.PocoVectorColumnTests` — 3 tests. Category: Service.

| Test                                                                           | Kind   | Verifies                                                                                 |
|--------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `AnEntityInsertNeverWritesTheVectorAndAnEntityUpdateNeverTouchesItAsync`       | Theory | An entity insert never writes the vector and an entity update never touches it.          |
| `AnEntityReadNeverSelectsOrMaterialisesTheVectorAsync`                         | Theory | An entity read never selects or materialises the vector.                                 |
| `OnlySqlThatCastsTheVectorToTextCanReadItBecauseNoVectorTypeIsRegisteredAsync` | Theory | Only SQL that casts the vector to text can read it because no vector type is registered. |

### PermissionSpecificationInsertTests

`Jube.Test.Schema.PocoSchema.Keys.PermissionSpecificationInsertTests` — 2 tests. Category: Service.

| Test                                                                             | Kind | Verifies                                                                                  |
|----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `AnEntityInsertWritesTheIdTheCallerSuppliesBecauseTheColumnIsNotAnIdentityAsync` | Fact | An entity insert writes the id the caller supplies because the column is not an identity. |
| `TheDatabaseGivesTheIdNoDefaultSoAnInsertThatLeavesItOutIsRefusedAsync`          | Fact | The database gives the id no default so an insert that leaves it out is refused.          |

### KeylessTablePrimaryKeyTests

`Jube.Test.Schema.PocoSchema.Keys.KeylessTablePrimaryKeyTests` — 1 test. Category: Service.

| Test                                                                     | Kind   | Verifies                                                                           |
|--------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `AnEntityOfATableThatNowDeclaresItsPrimaryKeyCanBeUpdatedByThatKeyAsync` | Theory | An entity of a table that now declares its primary key can be updated by that key. |

### PocoSchemaReaderRoundTripTests

`Jube.Test.Schema.PocoSchema.PocoSchemaReaderRoundTripTests` — 10 tests. Category: Unit.

| Test                                                                                                       | Kind | Verifies                                                                                                                                                            |
|------------------------------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ExactColumnTypesDefaultsGeneratedExpressionsIdentityAndCommentsRoundTrip`                                 | Fact | Exact column types defaults generated expressions identity and comments round trip.                                                                                 |
| `CompositeAndOrderedPrimaryKeysUniqueConstraintsIncludeColumnsAndDeferrabilityRoundTrip`                   | Fact | Composite and ordered primary keys unique constraints include columns and deferrability round trip.                                                                 |
| `SelfReferencingCompositeCrossSchemaAndNotValidForeignKeysWithActionsRoundTrip`                            | Fact | Self referencing composite cross schema and not valid foreign keys with actions round trip.                                                                         |
| `CheckConstraintsIncludingOneWithAParenthesisInAStringAndANotValidOneRoundTrip`                            | Fact | Check constraints including one with a parenthesis in a string and a not valid one round trip.                                                                      |
| `ExpressionPartialIncludingOperatorClassCollationAndNullsPlacementIndexesRoundTrip`                        | Fact | Expression partial including operator class collation and nulls placement indexes round trip.                                                                       |
| `QuotedAndCaseSensitiveNamesWithQuotesSpacesAndParenthesesRoundTrip`                                       | Fact | Quoted and case sensitive names with quotes spaces and parentheses round trip.                                                                                      |
| `PartitionedParentsRangeAndHashAndStorageOptionsRoundTripAndTheirPartitionChildrenAreDescribedByTheParent` | Fact | Partitioned parents range and hash and storage options round trip and their partition children are described by the parent, with bound, storage, comment and index. |
| `ATableInAnotherSchemaAndTheDatabaseLevelSchemasAndExtensionsRoundTrip`                                    | Fact | A table in another schema and the database level schemas and extensions round trip.                                                                                 |
| `TheWholeFixtureDescriptionIsIdenticalToTheOneFoldedFromTheEquivalentSql`                                  | Fact | The whole fixture description is identical to the one folded from the equivalent sql.                                                                               |
| `ATypeDescribedAsNothingIsReportedAsAnUnstatedTypeSoThatSilenceIsNeverTakenForAgreement`                   | Fact | A type described as nothing is reported as an unstated type so that silence is never taken for agreement.                                                           |

### PocoSchemaRepresentabilityTests

`Jube.Test.Schema.PocoSchema.PocoSchemaRepresentabilityTests` — 4 tests. Category: Unit.

| Test                                                                                              | Kind | Verifies                                                                                                          |
|---------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `TheMigrationDerivedDescriptionIsCompleteSoThatNothingInItIsLeftOutOfTheComparison`               | Fact | The migration derived description is complete so that nothing in it is left out of the comparison.                |
| `EveryFactOfTheMigrationDerivedDescriptionSurvivesBeingWrittenAsAttributesAndReadBack`            | Fact | Every fact of the migration derived description survives being written as attributes and read back.               |
| `TheCanonicalFormOfTheReadBackDescriptionIsIdenticalToTheOriginalIncludingBackingIndexesAndOrder` | Fact | The canonical form of the read back description is identical to the original including backing indexes and order. |
| `TheRealDescriptionExercisesEveryFacetSoThatTheRoundTripIsNotVacuous`                             | Fact | The real description exercises every facet so that the round trip is not vacuous.                                 |

### PocoSqlEquivalenceTests

`Jube.Test.Schema.PocoSchema.Mapping.PocoSqlEquivalenceTests` — 2 tests. Category: Service.

| Test                                                                                                                          | Kind | Verifies                                                                                                                                              |
|-------------------------------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TheStatementsLinq2dbWritesForEveryClassAreExactlyTheCheckedInSnapshot`                                                       | Fact | The statements linq2db writes for every class are exactly the checked in snapshot.                                                                    |
| `EveryStatementIsIdenticalToTheOneTakenBeforeTheCodeFirstPassExceptForTheColumnsListedInTheSelectsOfClassesThatGainedColumns` | Fact | Every statement is identical to the one taken before the code first pass except for the columns listed in the selects of classes that gained columns. |

### SchemaAttributeInertnessTests

`Jube.Test.Schema.PocoSchema.SchemaAttributeInertnessTests` — 4 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                  |
|--------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `EveryHouseSchemaAttributeDerivesFromSystemAttributeAndNeverFromALinqToDbMappingAttribute` | Fact | Every house schema attribute derives from system attribute and never from a linq to db mapping attribute. |
| `EveryHouseSchemaAttributeIsSealedAndCarriesDataAndNoBehaviour`                            | Fact | Every house schema attribute is sealed and carries data and no behaviour.                                 |
| `EveryHouseSchemaAttributeStatesWhereItAppliesAndIsNotInherited`                           | Fact | Every house schema attribute states where it applies and is not inherited.                                |
| `ExactlyTheClassPropertyAndAssemblyAttributesTheReaderConsumesAreDeclaredAndNoneMore`      | Fact | Exactly the class property and assembly attributes the reader consumes are declared and none more.        |

### RelationshipCatalogueTests

`Jube.Test.Schema.Rendering.RelationshipCatalogueTests` — 5 tests. Category: Unit.

| Test                                                                                                 | Kind | Verifies                                                                                                                |
|------------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `AnAssociationWithNoForeignKeyIsOneRelationshipLabelledMappedInCodeEvenThoughItIsMappedFromBothEnds` | Fact | An association with no foreign key is one relationship labelled mapped in code even though it is mapped from both ends. |
| `ADeclaredForeignKeyIsLabelledDeclaredAndTheSameJoinMappedInCodeIsNotListedAgain`                    | Fact | A declared foreign key is labelled declared and the same join mapped in code is not listed again.                       |
| `AForeignKeyThatNamesNoColumnsTakesTheReferencedPrimaryKey`                                          | Fact | A foreign key that names no columns takes the referenced primary key.                                                   |
| `AMultiColumnJoinIsOneLineJoinedByAnd`                                                               | Fact | A multi column join is one line joined by and.                                                                          |
| `ARelationshipToATableWithNoPageIsLeftOutOfTheCatalogue`                                             | Fact | A relationship to a table with no page is left out of the catalogue.                                                    |

### SchemaPageRoundTripTests

`Jube.Test.Schema.Rendering.SchemaPageRoundTripTests` — 1 test. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                                   |
|------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------|
| `TheSqlOfEveryRenderedPageFoldsBackToExactlyTheDescriptionItWasRenderedFrom` | Fact | The sql of every rendered page folds back to exactly the description it was rendered from. |

### SchemaAreasTests

`Jube.Test.Schema.Rendering.SchemaAreasTests` — 2 tests. Category: Unit.

| Test                                                                 | Kind | Verifies                                                                 |
|----------------------------------------------------------------------|------|--------------------------------------------------------------------------|
| `ARelationMatchingNoPrefixBelongsToOtherAndDoesNotThrow`             | Fact | A relation matching no prefix belongs to other and does not throw.       |
| `ARelationMatchingAPrefixBelongsToTheAreaThatOwnsIt`                 | Fact | A relation matching a prefix belongs to the area that owns it.           |

### SchemaPageSetTests

`Jube.Test.Schema.Rendering.SchemaPageSetTests` — 14 tests. Category: Unit.

| Test                                                                                    | Kind   | Verifies                                                                                                   |
|-----------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------------|
| `EveryRenderedTableBelongsToExactlyOneAreaAndOtherHoldsNoMoreThanTheLimit`              | Fact   | Every rendered table belongs to exactly one area and other holds no more than the limit.                   |
| `EveryAreaDirectoryAndTableFileNameIsSafeOnEveryFileSystem`                             | Fact   | Every area directory and table file name is safe on every file system.                                     |
| `ARelationNameBecomesAFileNameWithNoPathSeparatorOrSpecialCharacter`                    | Theory | A relation name becomes a file name with no path separator or special character.                           |
| `TwoRelationsWhoseNamesDifferOnlyByCaseAreRefusedBecauseTheirPagesWouldCollide`         | Fact   | Two relations whose names differ only by case are refused because their pages would collide.               |
| `TwoBuildsOfTheRealSchemaAreByteIdentical`                                              | Fact   | Two builds of the real schema are byte identical.                                                          |
| `EverySqlStatementOnEveryPageParsesWithThePostgresParser`                               | Fact   | Every sql statement on every page parses with the postgres parser.                                         |
| `ATableDeniedToDynamicSqlSaysSoOnItsPageAndAnotherTableSaysItMayBeRead`                 | Fact   | A table denied to dynamic sql says so on its page and another table says it may be read.                   |
| `EveryTablePageHasTheHeadingsThatNameTheTableSoAChunkStandsAlone`                       | Fact   | Every table page has the headings that name the table so a chunk stands alone.                             |
| `EveryTablePageCarriesTheFrontMatterTheDocumentationSiteNeedsToPlaceItInTheNavigation`  | Fact   | Every table page carries the front matter the documentation site needs to place it in the navigation.      |
| `TheParentOfEveryTablePageIsTheTitleOfItsAreaPageAndTheGrandParentIsTheOverview`        | Fact   | The parent of every table page is the title of its area page and the grand parent is the overview.         |
| `EveryRelativeLinkOnEveryPageLeadsToAPageThatExists`                                    | Fact   | Every relative link on every page leads to a page that exists.                                             |
| `NoPageMentionsASequenceBecauseTheSchemaDoesNotModelThem`                               | Fact   | No page mentions a sequence because the schema does not model them.                                        |
| `ThePageForAnExcludedRunnerTableIsNotWrittenButThePartitionsOfCacheSetHashAreOnItsPage` | Fact   | The page for an excluded runner table is not written but the partitions of cache set hash are on its page. |
| `EveryRenderedRelationHasAPageAndTheAreaListsAreComplete`                               | Fact   | Every rendered relation has a page and the area lists are complete.                                        |

### SchemaPageWriterTests

`Jube.Test.Schema.Rendering.SchemaPageWriterTests` — 7 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                |
|----------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `TheFirstRunWritesEveryPageAndTheSecondRunWritesNothing`                   | Fact | The first run writes every page and the second run writes nothing.                      |
| `APageIsRewrittenOnlyWhenItsContentDiffersAndTheOthersKeepTheirTimestamps` | Fact | A page is rewritten only when its content differs and the others keep their timestamps. |
| `ThePageOfADroppedTableIsDeletedAndSoIsItsEmptyDirectory`                  | Fact | The page of a dropped table is deleted and so is its empty directory.                   |
| `AHandWrittenPageUnderTheSchemaDirectoryIsNeverDeleted`                    | Fact | A hand written page under the schema directory is never deleted.                        |
| `AHandWrittenPageAtAPathTheGeneratorWantsIsNotOverwritten`                 | Fact | A hand written page at a path the generator wants is not overwritten.                   |
| `TheCheckNamesMissingChangedAndSurplusOwnedPagesAndWritesNothing`          | Fact | The check names missing changed and surplus owned pages and writes nothing.             |
| `APageIsWrittenAsUtf8WithNoByteOrderMarkAndLineFeedsOnly`                  | Fact | A page is written as utf8 with no byte order mark and line feeds only.                  |

### TablePageRenderingTests

`Jube.Test.Schema.Rendering.TablePageRenderingTests` — 13 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                     |
|--------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------|
| `IdentityAndGeneratedColumnsAreRenderedAsTheyAreDeclaredAndFoldBack`                       | Fact | Identity and generated columns are rendered as they are declared and fold back.                              |
| `DefaultsWithCastsAndTimeZonesAreParenthesisedSoTheyParseAndFoldBack`                      | Fact | Defaults with casts and time zones are parenthesised so they parse and fold back.                            |
| `ASerialColumnIsRenderedAsSerialSoNoSequenceIsMentioned`                                   | Fact | A serial column is rendered as serial so no sequence is mentioned.                                           |
| `PartialExpressionIncludeAndOrderedIndexesAreRenderedAsCreateIndexAndFoldBack`             | Fact | Partial expression include and ordered indexes are rendered as create index and fold back.                   |
| `PrimaryKeyUniqueCheckAndForeignKeyActionsAreRenderedInsideTheTableAndFoldBack`            | Fact | Primary key unique check and foreign key actions are rendered inside the table and fold back.                |
| `AConstraintThatIsNotValidatedIsAddedAfterTheTableBecauseCreateTableCannotCarryIt`         | Fact | A constraint that is not validated is added after the table because create table cannot carry it.            |
| `QuotedAndUnusualNamesAreQuotedInTheSqlAndFoldBack`                                        | Fact | Quoted and unusual names are quoted in the sql and fold back.                                                |
| `ACommentWithQuotesNewlinesAndMarkdownHostileTextIsExactInTheSqlAndSafeInTheProse`         | Fact | A comment with quotes newlines and markdown hostile text is exact in the sql and safe in the prose.          |
| `ATextThatClosesALiquidRawBlockCannotBeProtectedAndIsRefused`                              | Fact | A text that closes a liquid raw block cannot be protected and is refused.                                    |
| `ATableOfMoreThanTwentyFiveColumnsIsSplitIntoBlocksThatTogetherHoldEveryColumnOnceInOrder` | Fact | A table of more than twenty five columns is split into blocks that together hold every column once in order. |
| `APartitionedTableCarriesItsPartitionsOnItsOwnPageAndFoldsBack`                            | Fact | A partitioned table carries its partitions on its own page and folds back.                                   |
| `TwoRendersOfTheSameDescriptionAreByteIdentical`                                           | Fact | Two renders of the same description are byte identical.                                                      |
| `APageHasNoCarriageReturnNoByteOrderMarkNoTabNoTimestampAndNoAbsolutePath`                 | Fact | A page has no carriage return no byte order mark no tab no timestamp and no absolute path.                   |

## Interpreting the DO blocks

Tests of the interpreter that turns each DO block of the migrations into the statements it runs, evaluated against the
fold's state at that point in history, in `Jube.Schema/DoBlocks`. The interpreter works from the parsed PL/pgSQL tree,
evaluates `format()` with PostgreSQL's own quoting rules, answers existence guards and catalogue queries
(`information_schema`, `pg_class`, `pg_attribute`, `pg_constraint`, `pg_index`, `pg_indexes`, `pg_description`,
`pg_namespace`, `pg_sequences`, `pg_depend`) from the fold, and refuses anything outside the shapes the migrations use.
The unit tests use synthetic blocks; the real-migration tests pin how many blocks fall under each template, how many
statements each ran, and that none is left unevaluated.

### CatalogueJoinPropertyTests

`Jube.Test.Schema.DoBlocks.CatalogueJoinPropertyTests` — 4 tests. Category: Unit.

| Test                                                                                  | Kind | Verifies                                                                                              |
|---------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `TheThreeWayJoinOverTheWholeRealSchemaReturnsExactlyTheCommentedColumnsThatMatch`     | Fact | The three way join over the whole real schema returns exactly the commented columns that match.       |
| `EveryTableThatHasAColumnIsListedByTheLoopOverTheWholeRealSchema`                     | Fact | Every table that has a column is listed by the loop over the whole real schema.                       |
| `TheIndexesJoinOverTheWholeRealSchemaListsEveryIndexOfEveryTableOnceByRegclass`       | Fact | The indexes join over the whole real schema lists every index of every table once by regclass.        |
| `TheCommentsOfTheVersionTablesAreFoundThroughTheLeftTrimJoinOfTheRealCompletionBlock` | Fact | The comments of the version tables are found through the left trim join of the real completion block. |

### CatalogueQueryShapeTests

`Jube.Test.Schema.DoBlocks.CatalogueQueryShapeTests` — 30 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                              |
|------------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------------|
| `InformationSchemaTablesListsTheBaseTablesOfTheNamedSchemaInNameOrder`             | Fact   | Information schema tables lists the base tables of the named schema in name order.                    |
| `InformationSchemaTablesFiltersOnTheTableType`                                     | Fact   | Information schema tables filters on the table type.                                                  |
| `InformationSchemaColumnsGivesOrdinalPositionAndNullabilityInColumnOrder`          | Fact   | Information schema columns gives ordinal position and nullability in column order.                    |
| `EveryTableThatHasAColumnOfAGivenNameIsListed`                                     | Fact   | Every table that has a column of a given name is listed.                                              |
| `PgClassWithTheNamespaceGivesRelkindRForATablePForAPartitionedTableAndIForAnIndex` | Fact   | Pg class with the namespace gives relkind r for a table p for a partitioned table and i for an index. |
| `PgAttributeOfARegclassGivesTheColumnsInOrderAndNeverADroppedOne`                  | Fact   | Pg attribute of a regclass gives the columns in order and never a dropped one.                        |
| `PgAttributeOfAnIndexGivesItsKeysThenItsIncludedColumns`                           | Fact   | Pg attribute of an index gives its keys then its included columns.                                    |
| `PgConstraintOfARegclassGivesTheNameAndTheTypeLetter`                              | Fact   | Pg constraint of a regclass gives the name and the type letter.                                       |
| `PgIndexJoinedToPgClassNamesTheIndexesOfATable`                                    | Fact   | Pg index joined to pg class names the indexes of a table.                                             |
| `PgIndexesGivesTheDefinitionOfAPlainIndexAsPostgresPrintsIt`                       | Fact   | Pg indexes gives the definition of a plain index as postgres prints it.                               |
| `PgIndexesDefinitionMatchesALikeOnTheKeyAndIncludeListTheWayTheMigrationUsesIt`    | Fact   | Pg indexes definition matches a like on the key and include list the way the migration uses it.       |
| `APartialIndexDefinitionEndsWithItsWhereClauseSoAKeyListLikeDoesNotMatchIt`        | Fact   | A partial index definition ends with its where clause so a key list like does not match it.           |
| `TheFoldDoesNotDescribeSequencesSoTheSequenceCatalogueIsEmpty`                     | Fact   | The fold does not describe sequences so the sequence catalogue is empty.                              |
| `PgDescriptionGivesATableCommentAtSubidZeroAndAColumnCommentAtItsAttnum`           | Fact   | Pg description gives a table comment at subid zero and a column comment at its attnum.                |
| `PgDescriptionJoinedToPgAttributeNamesTheColumnOfEachColumnComment`                | Fact   | Pg description joined to pg attribute names the column of each column comment.                        |
| `AnIndexCommentIsAPgDescriptionRowOfTheIndexRelation`                              | Fact   | An index comment is a pg description row of the index relation.                                       |
| `ColDescriptionOfAColumnReturnsItsCommentAndNullForOneWithNone`                    | Fact   | Col description of a column returns its comment and null for one with none.                           |
| `AFreshlyBuiltDatabaseHoldsNoRowsSoTheStatisticsReadZero`                          | Fact   | A freshly built database holds no rows so the statistics read zero.                                   |
| `ARegclassIsPrintedQuotedWhenNeededAndQualifiedOnlyOutsideThePublicSchema`         | Fact   | A regclass is printed quoted when needed and qualified only outside the public schema.                |
| `CastingAMissingRelationToRegclassIsNotEvaluableBecauseThePostgresBlockWouldFail`  | Fact   | Casting a missing relation to regclass is not evaluable because the postgres block would fail.        |
| `LimitStopsAfterTheFirstRows`                                                      | Fact   | Limit stops after the first rows.                                                                     |
| `ANameThatBothJoinedTablesHaveIsAmbiguousAndRefused`                               | Fact   | A name that both joined tables have is ambiguous and refused.                                         |
| `RowsComeInOrderOfSchemaAndNameWhateverTheOrderTheFoldHoldsThem`                   | Fact   | Rows come in order of schema and name whatever the order the fold holds them.                         |
| `AVariableInTheQueryIsTheValueOfThatVariable`                                      | Fact   | A variable in the query is the value of that variable.                                                |
| `AClauseTheModelDoesNotImplementIsRefusedByName`                                   | Theory | A clause the model does not implement is refused by name.                                             |
| `AnOuterJoinIsRefused`                                                             | Fact   | An outer join is refused.                                                                             |
| `AStarTargetIsRefused`                                                             | Fact   | A star target is refused.                                                                             |
| `ATableThatIsNotPartOfTheCatalogueModelIsRefusedByName`                            | Fact   | A table that is not part of the catalogue model is refused by name.                                   |
| `AColumnTheModelDoesNotCarryIsRefusedByName`                                       | Fact   | A column the model does not carry is refused by name.                                                 |
| `AFunctionThatReadsTheClockIsRefusedSoTheResultNeverDependsOnTheDate`              | Fact   | A function that reads the clock is refused so the result never depends on the date.                   |

### DoBlockClassifierTests

`Jube.Test.Schema.DoBlocks.DoBlockClassifierTests` — 12 tests. Category: Unit.

| Test                                                                              | Kind | Verifies                                                                                        |
|-----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------|
| `ABlockOfInsertsUpdatesAndDeletesIsDataOnly`                                      | Fact | A block of inserts updates and deletes is data only.                                            |
| `ADdlKeywordInsideAStringOfADataStatementDoesNotMakeABlockSchemaWork`             | Fact | A ddl keyword inside a string of a data statement does not make a block schema work.            |
| `ALiteralDataStatementExecutedDynamicallyIsStillDataOnly`                         | Fact | A literal data statement executed dynamically is still data only.                               |
| `SelectsPerformRaiseDiagnosticsLoopsAndAssignmentsAreDataOnly`                    | Fact | Selects perform raise diagnostics loops and assignments are data only.                          |
| `ABlockWhoseOnlySchemaStatementsAreOnItsOwnTemporaryTablesIsTemporaryObjectsOnly` | Fact | A block whose only schema statements are on its own temporary tables is temporary objects only. |
| `AlteringATableThatTheBlockDidNotCreateTemporaryNeedsInterpretation`              | Fact | Altering a table that the block did not create temporary needs interpretation.                  |
| `ATableOfTheSameNameInAnExplicitSchemaIsNotTheTemporaryTable`                     | Fact | A table of the same name in an explicit schema is not the temporary table.                      |
| `ACommentOrACreateOrADropOfARealObjectNeedsInterpretation`                        | Fact | A comment or a create or a drop of a real object needs interpretation.                          |
| `ADynamicStatementThatIsNotALiteralDataStatementNeedsInterpretation`              | Fact | A dynamic statement that is not a literal data statement needs interpretation.                  |
| `ASchemaStatementDeepInsideAnIfOrALoopStillNeedsInterpretation`                   | Fact | A schema statement deep inside an if or a loop still needs interpretation.                      |
| `ABlockThatDoesNotParseNeedsInterpretationSoItCanBeReported`                      | Fact | A block that does not parse needs interpretation so it can be reported.                         |
| `ADataBlockHasNoReason`                                                           | Fact | A data block has no reason.                                                                     |

### DoBlockFoldPropagationTests

`Jube.Test.Schema.DoBlocks.DoBlockFoldPropagationTests` — 16 tests. Category: Unit.

| Test                                                                                       | Kind | Verifies                                                                                                  |
|--------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------|
| `APatternRenameOfTablesColumnsConstraintsIndexesAndCommentsCarriesEveryObjectToItsNewName` | Fact | A pattern rename of tables columns constraints indexes and comments carries every object to its new name. |
| `ARenamedColumnIsFollowedByTheIndexExpressionAndTheConstraintColumnsThatUsedIt`            | Fact | A renamed column is followed by the index expression and the constraint columns that used it.             |
| `ARenamedTableIsFollowedByTheForeignKeyThatReferencesIt`                                   | Fact | A renamed table is followed by the foreign key that references it.                                        |
| `ALaterStatementOnTheRenamedTableAppliesAtItsPlaceInHistory`                               | Fact | A later statement on the renamed table applies at its place in history.                                   |
| `AStatementOnTheOldNameAfterTheRenameIsAnUnhandledStatementNotSilentlyAccepted`            | Fact | A statement on the old name after the rename is an unhandled statement not silently accepted.             |
| `TheBlocksEffectIsRecordedAsEvaluatedWithItsTemplateAndTheNumberOfStatementsItRan`         | Fact | The blocks effect is recorded as evaluated with its template and the number of statements it ran.         |
| `TheNestedStatementsAreCountedApartFromTheRecordedOnesSoTheRecordedTotalStaysExact`        | Fact | The nested statements are counted apart from the recorded ones so the recorded total stays exact.         |
| `ARenameLoopThatFindsNothingToRenameChangesNothing`                                        | Fact | A rename loop that finds nothing to rename changes nothing.                                               |
| `AGuardedRenameRunsOnlyWhileTheOldNameExistsSoRunningTheSameBlockTwiceIsHarmless`          | Fact | A guarded rename runs only while the old name exists so running the same block twice is harmless.         |
| `ABlockThatCannotBeEvaluatedLeavesTheFoldUnchangedAndIsRecordedAsPendingAndUnhandled`      | Fact | A block that cannot be evaluated leaves the fold unchanged and is recorded as pending and unhandled.      |
| `AStatementTheBlockExecutesThatTheFoldCannotApplyIsKeptAsUnhandled`                        | Fact | A statement the block executes that the fold cannot apply is kept as unhandled.                           |
| `ATemporaryTableTheBlockCreatesHasNoEffectAndDoesNotLeakIntoTheNextMigration`              | Fact | A temporary table the block creates has no effect and does not leak into the next migration.              |
| `ADeclaredExclusionLeavesTheFoldAloneAndSaysWhy`                                           | Fact | A declared exclusion leaves the fold alone and says why.                                                  |
| `ADataOnlyBlockIsPositivelyClassifiedAndTheFoldIsUntouched`                                | Fact | A data only block is positively classified and the fold is untouched.                                     |
| `TwoFoldsOfTheSameBlocksAreIdenticalInEveryResolutionAndInTheDescription`                  | Fact | Two folds of the same blocks are identical in every resolution and in the description.                    |
| `TheFoldWithoutAnInterpreterStillLeavesTheBlockPendingAsBefore`                            | Fact | The fold without an interpreter still leaves the block pending as before.                                 |

### DoBlockTemplateRecognitionTests

`Jube.Test.Schema.DoBlocks.DoBlockTemplateRecognitionTests` — 6 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                         |
|-----------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `AnIfThatGuardsAFormattedExecuteIsTheGuardedDynamicStatementTemplate` | Fact | An if that guards a formatted execute is the guarded dynamic statement template. |
| `AnIfThatGuardsLiteralDdlIsTheGuardedLiteralStatementTemplate`        | Fact | An if that guards literal ddl is the guarded literal statement template.         |
| `LiteralDdlWithNoGuardIsTheLiteralStatementsTemplate`                 | Fact | Literal ddl with no guard is the literal statements template.                    |
| `AnyLoopIsTheCatalogueLoopTemplate`                                   | Fact | Any loop is the catalogue loop template.                                         |
| `ASelectIntoAVariableIsTheScalarLookupTemplate`                       | Fact | A select into a variable is the scalar lookup template.                          |
| `TheTemplateIsDecidedByTheShapeOfTheBlockNotByWhetherTheGuardHeld`    | Fact | The template is decided by the shape of the block not by whether the guard held. |

### ExpressionSemanticsTests

`Jube.Test.Schema.DoBlocks.ExpressionSemanticsTests` — 9 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                             |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `ComparisonsAndArithmeticFollowPostgres`                                 | Theory | Comparisons and arithmetic follow postgres.                                          |
| `AnUnknownConditionTakesTheElseBranchAndThreeValuedLogicHolds`           | Theory | An unknown condition takes the else branch and three valued logic holds.             |
| `InListsFollowPostgresIncludingNulls`                                    | Theory | In lists follow postgres including nulls.                                            |
| `TheFunctionsTheMigrationsUseGiveWhatPostgresGives`                      | Theory | The functions the migrations use give what postgres gives.                           |
| `AnArrayLiteralHoldsItsElementsInOrder`                                  | Fact   | An array literal holds its elements in order.                                        |
| `AStrictFunctionGivenANullGivesNullWithoutRunning`                       | Fact   | A strict function given a null gives null without running.                           |
| `ComparisonsAcrossKindsOrOfUnsupportedKindAreRefusedNotGuessed`          | Theory | Comparisons across kinds or of unsupported kind are refused not guessed.             |
| `ToRegclassParsesQuotedNamesWithDoubledQuotesAndRefusesMoreThanTwoParts` | Fact   | To regclass parses quoted names with doubled quotes and refuses more than two parts. |
| `ToRegclassOfASchemaQualifiedNameLooksOnlyInThatSchema`                  | Fact   | To regclass of a schema qualified name looks only in that schema.                    |

### GuardedStatementTemplateTests

`Jube.Test.Schema.DoBlocks.GuardedStatementTemplateTests` — 16 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `AStatementGuardedByAnExistingTableIsExecutedWithItsFormatEvaluated`           | Fact | A statement guarded by an existing table is executed with its format evaluated.              |
| `TheSameStatementGuardedByAMissingTableIsNotExecutedAndTheBlockStillEvaluates` | Fact | The same statement guarded by a missing table is not executed and the block still evaluates. |
| `ATableInAnotherSchemaDoesNotSatisfyAGuardOnThePublicSchema`                   | Fact | A table in another schema does not satisfy a guard on the public schema.                     |
| `AColumnGuardIsTrueOnlyForTheNamedColumnOfTheNamedTable`                       | Fact | A column guard is true only for the named column of the named table.                         |
| `ARenameGuardedByTheOldNameExistingAndTheNewNameNotExistingRunsOnlyThen`       | Fact | A rename guarded by the old name existing and the new name not existing runs only then.      |
| `ToRegclassIsNullForAMissingRelationAndFoldsUnquotedNamesToLowerCase`          | Fact | To regclass is null for a missing relation and folds unquoted names to lower case.           |
| `ToRegclassFindsAnIndexAsWellAsATable`                                         | Fact | To regclass finds an index as well as a table.                                               |
| `LiteralStatementsWithNoGuardAreExecutedInOrder`                               | Fact | Literal statements with no guard are executed in order.                                      |
| `DataStatementsAreNotExecutedAgainstTheFold`                                   | Fact | Data statements are not executed against the fold.                                           |
| `TheBranchOfAnIfElsifElseChainThatHoldsIsTheOneRun`                            | Fact | The branch of an if elsif else chain that holds is the one run.                              |
| `ANullConditionTakesTheElseBranchAsPostgresDoes`                               | Fact | A null condition takes the else branch as postgres does.                                     |
| `ReturnEndsTheBlockAtOnce`                                                     | Fact | Return ends the block at once.                                                               |
| `VariablesAreDeclaredAssignedAndUsedInTheStatementText`                        | Fact | Variables are declared assigned and used in the statement text.                              |
| `RaiseNoticeIsIgnoredAndRaiseExceptionIsNotEvaluable`                          | Fact | Raise notice is ignored and raise exception is not evaluable.                                |
| `ALocalStatementDoesNotChangeTheFoldItIsOnlyReportedInExecuted`                | Fact | A local statement does not change the fold it is only reported in executed.                  |
| `TheOutcomeIsTheSameOnEveryEvaluation`                                         | Fact | The outcome is the same on every evaluation.                                                 |

### LoopAndFlowTests

`Jube.Test.Schema.DoBlocks.LoopAndFlowTests` — 18 tests. Category: Unit.

| Test                                                                                        | Kind | Verifies                                                                                                    |
|---------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `ForeachOverAnArrayRunsTheBodyOncePerElementInOrder`                                        | Fact | Foreach over an array runs the body once per element in order.                                              |
| `ContinueSkipsTheRestOfTheIterationAndExitLeavesTheLoop`                                    | Fact | Continue skips the rest of the iteration and exit leaves the loop.                                          |
| `ExitWhenAndContinueWhenTakeTheirConditionFromTheText`                                      | Fact | Exit when and continue when take their condition from the text.                                             |
| `AWhileLoopRunsUntilItsConditionFails`                                                      | Fact | A while loop runs until its condition fails.                                                                |
| `AWhileLoopThatNeverEndsIsRefusedRatherThanHung`                                            | Fact | A while loop that never ends is refused rather than hung.                                                   |
| `NestedLoopsSeeTheOuterVariable`                                                            | Fact | Nested loops see the outer variable.                                                                        |
| `ARecordFieldNamedInTheLoopBodyIsTheColumnOfTheCurrentRow`                                  | Fact | A record field named in the loop body is the column of the current row.                                     |
| `ARecordFieldThatIsNotAColumnOfTheQueryIsRefused`                                           | Fact | A record field that is not a column of the query is refused.                                                |
| `ALoopOverAnEmptyResultRunsNeverButStillEvaluates`                                          | Fact | A loop over an empty result runs never but still evaluates.                                                 |
| `ScalarLookupIntoAVariableThenGuardedExecuteMakesTheStatementDependOnTheCommentAtThatPoint` | Fact | Scalar lookup into a variable then guarded execute makes the statement depend on the comment at that point. |
| `ALookupInDataThatTheModelDoesNotHoldMakesTheVariableUnknownAndUsingItIsRefused`            | Fact | A lookup in data that the model does not hold makes the variable unknown and using it is refused.           |
| `AnAssignmentTheModelCannotComputeMakesTheVariableUnknownAndUsingItIsRefused`               | Fact | An assignment the model cannot compute makes the variable unknown and using it is refused.                  |
| `AConditionTheModelCannotComputeIsRefusedNotSkipped`                                        | Fact | A condition the model cannot compute is refused not skipped.                                                |
| `ADynamicStatementThatIsNullIsRefused`                                                      | Fact | A dynamic statement that is null is refused.                                                                |
| `AnExceptionHandlerIsRefused`                                                               | Fact | An exception handler is refused.                                                                            |
| `AnIntegerForLoopIsRefusedBecauseNoSchemaBlockNeedsOne`                                     | Fact | An integer for loop is refused because no schema block needs one.                                           |
| `ABlockThatIsNotPlpgsqlIsRefused`                                                           | Fact | A block that is not plpgsql is refused.                                                                     |
| `GetDiagnosticsLeavesItsTargetUnknownAndDoesNotChangeTheSchema`                             | Fact | Get diagnostics leaves its target unknown and does not change the schema.                                   |

### PostgresFormatTests

`Jube.Test.Schema.DoBlocks.PostgresFormatTests` — 20 tests. Category: Unit.

| Test                                                              | Kind   | Verifies                                                                      |
|-------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `APercentSignDoublesToALiteralPercentSign`                        | Fact   | A percent sign doubles to a literal percent sign.                             |
| `TextWithNoSpecifierIsReturnedAsItIs`                             | Fact   | Text with no specifier is returned as it is.                                  |
| `SStandsForTheTextOfTheArgumentAndANullGivesNothing`              | Fact   | S stands for the text of the argument and a null gives nothing.               |
| `SRendersABooleanAsPostgresDoesWithTAndF`                         | Fact   | S renders a boolean as postgres does with t and f.                            |
| `IQuotesAnIdentifierExactlyWhenPostgresQuoteIdentWould`           | Theory | I quotes an identifier exactly when postgres quote ident would.               |
| `INeverQuotesAnUnreservedKeywordButQuotesAReservedOne`            | Fact   | I never quotes an unreserved keyword but quotes a reserved one.               |
| `IGivenANullRefusesAsPostgresDoes`                                | Fact   | I given a null refuses as postgres does.                                      |
| `LQuotesALiteralDoublingQuotesAndPrefixingEWhenThereIsABackslash` | Theory | L quotes a literal doubling quotes and prefixing e when there is a backslash. |
| `LGivenANullWritesTheKeywordNullUnquoted`                         | Fact   | L given a null writes the keyword null unquoted.                              |
| `LRendersANumberAsAQuotedLiteralAsPostgresDoes`                   | Fact   | L renders a number as a quoted literal as postgres does.                      |
| `AnExplicitPositionPicksTheArgumentAndMayRepeatOrReorderIt`       | Fact   | An explicit position picks the argument and may repeat or reorder it.         |
| `NumberedAndUnnumberedSpecifiersMixedAreRefusedRatherThanGuessed` | Fact   | Numbered and unnumbered specifiers mixed are refused rather than guessed.     |
| `AWidthPadsOnTheLeftAndTheMinusFlagPadsOnTheRight`                | Fact   | A width pads on the left and the minus flag pads on the right.                |
| `AWidthDoesNotTruncateALongerValue`                               | Fact   | A width does not truncate a longer value.                                     |
| `TooFewArgumentsIsAnErrorAsInPostgres`                            | Fact   | Too few arguments is an error as in postgres.                                 |
| `ExtraArgumentsAreIgnoredAsInPostgres`                            | Fact   | Extra arguments are ignored as in postgres.                                   |
| `AnUnknownConversionIsRefused`                                    | Fact   | An unknown conversion is refused.                                             |
| `AFormatThatEndsInsideASpecifierIsRefused`                        | Fact   | A format that ends inside a specifier is refused.                             |
| `AWidthTakenFromAnArgumentIsRefusedRatherThanGuessed`             | Fact   | A width taken from an argument is refused rather than guessed.                |
| `ARealCommentStatementIsBuiltWithTheDocumentedQuoting`            | Fact   | A real comment statement is built with the documented quoting.                |

### PostgresRegexAndLikeTests

`Jube.Test.Schema.DoBlocks.PostgresRegexAndLikeTests` — 15 tests. Category: Unit.

| Test                                                                       | Kind   | Verifies                                                                                   |
|----------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------|
| `WithoutTheGlobalFlagOnlyTheFirstMatchIsReplaced`                          | Fact   | Without the global flag only the first match is replaced.                                  |
| `WithTheGlobalFlagEveryMatchIsReplaced`                                    | Fact   | With the global flag every match is replaced.                                              |
| `ABackslashDigitInTheReplacementIsTheCapturedGroup`                        | Fact   | A backslash digit in the replacement is the captured group.                                |
| `ABackslashAmpersandInTheReplacementIsTheWholeMatch`                       | Fact   | A backslash ampersand in the replacement is the whole match.                               |
| `ADollarSignInTheReplacementIsLiteralAsItIsInPostgres`                     | Fact   | A dollar sign in the replacement is literal as it is in postgres.                          |
| `ADoubledBackslashInTheReplacementIsOneBackslash`                          | Fact   | A doubled backslash in the replacement is one backslash.                                   |
| `ALookaheadPatternReplacesOnlyWhereItHolds`                                | Fact   | A lookahead pattern replaces only where it holds.                                          |
| `TheDotMatchesANewlineAsAPostgresAdvancedRegularExpressionDoesByDefault`   | Fact   | The dot matches a newline as a postgres advanced regular expression does by default.       |
| `TheTildeOperatorMatchesAnywhereInTheText`                                 | Fact   | The tilde operator matches anywhere in the text.                                           |
| `AnEscapedDollarIsAcceptedAsALiteral`                                      | Fact   | An escaped dollar is accepted as a literal.                                                |
| `AnUnsupportedReplaceFlagIsRefused`                                        | Fact   | An unsupported replace flag is refused.                                                    |
| `APatternWhoseMeaningDiffersBetweenPostgresAndTheModelIsRefusedNotGuessed` | Fact   | A pattern whose meaning differs between postgres and the model is refused and not guessed. |
| `LikeFollowsPostgresWildcardsAndBackslashEscapes`                          | Theory | Like follows postgres wildcards and backslash escapes.                                     |
| `LikeMatchesTheWholeTextNotAPart`                                          | Fact   | Like matches the whole text not a part.                                                    |
| `ALikePatternEndingInALoneEscapeIsRefused`                                 | Fact   | A like pattern ending in a lone escape is refused.                                         |

### RealDoBlockTests

`Jube.Test.Schema.DoBlocks.RealDoBlockTests` — 16 tests. Category: Unit.

| Test                                                                                                   | Kind | Verifies                                                                                                                    |
|--------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------|
| `EveryDoBlockOfTheRealMigrationsIsClassifiedAndTheCountsOfEachDispositionArePinned`                    | Fact | Every do block of the real migrations is classified and the counts of each disposition are pinned.                          |
| `TheEvaluatedBlocksPerTemplateAndTheStatementsEachTemplateRanArePinned`                                | Fact | The evaluated blocks per template and the statements each template ran are pinned.                                          |
| `NoDoBlockIsLeftUnevaluableOrUnexcluded`                                                               | Fact | No do block is left unevaluable or unexcluded.                                                                              |
| `EveryDoBlockThatCarriesSchemaDdlPerTheAnalyserIsEvaluatedExcludedOrOnlyTouchesItsOwnTemporaryTables`  | Fact | Every do block that carries schema ddl per the analyser is evaluated excluded or only touches its own temporary tables.     |
| `EveryBlockClassifiedAsDataOnlyCarriesNoSchemaDdlPerTheAnalyserEither`                                 | Fact | Every block classified as data only carries no schema ddl per the analyser either.                                          |
| `TheOnlyExclusionIsTheMonthlyPartitionBlockAndItStatesWhy`                                             | Fact | The only exclusion is the monthly partition block and it states why.                                                        |
| `TheExcludedBlockReallyDependsOnTheClockAndTheInterpreterRefusesToGuessIt`                             | Fact | The excluded block really depends on the clock and the interpreter refuses to guess it.                                     |
| `TheRenamesAreEvaluatedAgainstTheStateAtTheirPlaceSoTheOldNamesAreGoneAndTheNewOnesCarryTheirComments` | Fact | The renames are evaluated against the state at their place so the old names are gone and the new ones carry their comments. |
| `TheColumnsAndConstraintsOfTheRenamedTablesAreRenamedToo`                                              | Fact | The columns and constraints of the renamed tables are renamed too.                                                          |
| `EveryTableThatHadTheFlagColumnAtThatPointInHistoryCarriesTheFlagComment`                              | Fact | Every table that had the flag column at that point in history carries the flag comment.                                     |
| `ACommentBlockWhoseTableDidNotExistYetAtThatPointInHistoryChangesNothingThen`                          | Fact | A comment block whose table did not exist yet at that point in history changes nothing then.                                |
| `TheCaseEventTypeCommentNamesTheLaterTypesAndKeepsItsClosingSentence`                                  | Fact | The comment on the case event type names the later types and keeps its closing sentence.                                    |
| `CommentsReachedThroughDoBlocksAreInTheDescriptionBeforeAnyLiveComparison`                             | Fact | Comments reached through do blocks are in the description before any live comparison.                                       |
| `TwoFoldsOfTheRealMigrationsGiveTheSameResolutionsAndTheSameCanonicalDescription`                      | Fact | Two folds of the real migrations give the same resolutions and the same canonical description.                              |
| `TheResolutionsAreInTheOrderOfTheMigrationsSoTheyReadAsHistory`                                        | Fact | The resolutions are in the order of the migrations so they read as history.                                                 |
| `AFoldOfOnlyTheMigrationsUpToAVersionGivesTheStateAtThatPointNotTheEndState`                           | Fact | A fold of only the migrations up to a version gives the state at that point not the end state.                              |

### RagChunkReadersLogicalDeleteTests

`Jube.Test.Service.Query.RagCorpusSync.RagChunkReadersLogicalDeleteTests` — 8 tests. Category: Service.

| Test                                                                                   | Kind | Verifies                                                                                         |
|----------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------|
| `TheByHashLookupDoesNotReturnALogicallyDeletedChunkAsync`                              | Fact | The by hash lookup does not return a logically deleted chunk.                                    |
| `TheByParentLookupDoesNotReturnALogicallyDeletedChunkAsync`                            | Fact | The by parent lookup does not return a logically deleted chunk.                                  |
| `TheByQualifiedNameLookupDoesNotReturnALogicallyDeletedChunkAsync`                     | Fact | The by qualified name lookup does not return a logically deleted chunk.                          |
| `TheTextOnlySearchDoesNotReturnALogicallyDeletedChunkAsync`                            | Fact | The text only search does not return a logically deleted chunk.                                  |
| `TheHybridSearchDoesNotReturnALogicallyDeletedChunkEvenWhenItsVectorIsTheNearestAsync` | Fact | The hybrid search does not return a logically deleted chunk even when its vector is the nearest. |
| `TheStartupCountDoesNotCountALogicallyDeletedChunkAsync`                               | Fact | The startup count does not count a logically deleted chunk.                                      |
| `TheDynamicSqlTemplateForTheTableLeavesOutALogicallyDeletedChunkAsync`                 | Fact | The dynamic sql template for the table leaves out a logically deleted chunk.                     |
| `DynamicSqlMayNotReadTheSyncHistoryTable`                                              | Fact | Dynamic sql may not read the sync history table.                                                 |

### RagCorpusSyncFullCorpusTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncFullCorpusTests` — 1 test. Category: Service.

| Test                                                                                                                      | Kind | Verifies                                                                                                                                     |
|---------------------------------------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------------------------------------------|
| `TheCommittedCorpusIsSyncedOntoAnEmptyTableAndOntoTheLegacyRowsAndASecondStartUpWritesNothingAndTheTimesAreReportedAsync` | Fact | The committed corpus is synced onto an empty table and onto the legacy rows and a second start up writes nothing and the times are reported. |

### RagCorpusSyncInterruptionTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncInterruptionTests` — 2 tests. Category: Service.

| Test                                                                                 | Kind   | Verifies                                                                                     |
|--------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `AnInterruptedRunLeavesNoAppliedRowAndRemovalsHappenOnlyAfterInsertsAndUpdatesAsync` | Theory | An interrupted run leaves no applied row and removals happen only after inserts and updates. |
| `TwoStartersAtOnceHaveOneRunAndTheOtherExitOnTheLockAsync`                           | Fact   | Two starters at once have one run and the other exit on the lock.                            |

### RagCorpusSyncJobTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncJobTests` — 14 tests. Category: Service.

| Test                                                                                            | Kind   | Verifies                                                                                                                                                                                |
|-------------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnEmptyTableIsFilledWithExactlyTheCorpusAsync`                                                 | Fact   | An empty table is filled with exactly the corpus.                                                                                                                                       |
| `ATableAlreadyInStepIsOneDigestComparisonAndNoWritesAsync`                                      | Fact   | A table already in step is one digest comparison and no writes.                                                                                                                         |
| `TouchingEveryFileOfAnUnchangedCorpusStillSkipsTheSyncAsync`                                    | Fact   | Touching every file of an unchanged corpus still skips the sync.                                                                                                                        |
| `ALegacyTableConvergesToTheCorpusByHashWritingOnlyTheDifferenceAsync`                           | Fact   | A legacy table converges to the corpus by hash writing only the difference.                                                                                                             |
| `ChangingOneSourceWritesOnlyTheHashesThatChangedAsync`                                          | Fact   | Changing one source writes only the hashes that changed.                                                                                                                                |
| `ShiftingTheLinesOfAChunkUpdatesItsMetadataAndLeavesItsVectorAloneAsync`                        | Fact   | Shifting the lines of a chunk updates its metadata and leaves its vector alone.                                                                                                         |
| `ARemovedChunkIsLoggedDeletedWithItsVectorClearedAndRevivedWithItsVectorWhenItReturnsAsync`     | Fact   | A removed chunk is logged deleted with its vector cleared and revived with its vector when it returns.                                                                                  |
| `APendingRowGainsItsVectorWhenALaterCorpusHasItAsync`                                           | Fact   | A pending row gains its vector when a later corpus has it.                                                                                                                              |
| `AnExistingVectorIsNeverReplacedByNullWhenTheCorpusListsTheChunkAsPendingAsync`                 | Fact   | An existing vector is never replaced by null when the corpus lists the chunk as pending.                                                                                                |
| `ProgressCountersAreMonotonicAndTheFourCountsAddUpAsync`                                        | Fact   | Progress counters are monotonic and the four counts add up.                                                                                                                             |
| `TheRunRecordsTheHostNameAndUtcDatesAsync`                                                      | Fact   | The run records the host name and utc dates.                                                                                                                                            |
| `ARunLeftRunningByAKilledNodeIsMarkedCancelledByTheNextRunAsync`                                | Fact   | A run left running by a killed node is marked cancelled by the next run.                                                                                                                |
| `ACorpusWrittenByTheGeneratorBuildIsReadAndSyncedAsync`                                         | Fact   | A corpus written by the generator build is read and synced as it stands: chunks without a vector are loaded without one, the corpus directory is not written, and a restart is in step. |
| `AfterEveryRandomChangeTheLiveRowsEqualTheCorpusTheCountsAddUpAndASecondSyncWritesNothingAsync` | Theory | After every random change the live rows equal the corpus the counts add up and a second sync writes nothing.                                                                            |

### RagCorpusSyncJobsTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncJobsTests` — 5 tests. Category: Service.

| Test                                                                                   | Kind | Verifies                                                                                             |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `WithTheSwitchOffNothingIsReadAndNothingIsWrittenAsync`                                | Fact | With the switch off nothing is read and nothing is written.                                          |
| `WithAskJoobySwitchedOffNothingIsLockedReadOrWrittenAndOneLineSaysWhyAsync`            | Fact | With ask jooby switched off nothing is locked read or written and one line says why.                 |
| `WithTheSwitchOnTheSyncRunsOnceAtStartAndTheJobEndsAndIsVisibleToTheJobTelemetryAsync` | Fact | With the switch on the sync runs once at start and the job ends and is visible to the job telemetry. |
| `ARestartOfTheNodeIsWhatTriggersTheNextCheckAndAnUnchangedCorpusIsSkippedAsync`        | Fact | A restart of the node is what triggers the next check and an unchanged corpus is skipped.            |
| `AFailedSyncIsCountedAsAFailureOfTheJobTelemetryAsync`                                 | Fact | A failed sync is counted as a failure of the job telemetry.                                          |

### RagCorpusSyncRefusalTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncRefusalTests` — 12 tests. Category: Service. Collection: Database.

| Test                                                                         | Kind | Verifies                                                                                |
|------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `ACorpusFileThatCannotBeReadIsRefusedAndNothingIsWrittenAsync`               | Fact | A corpus file that cannot be read is refused and nothing is written.                    |
| `AChunkWhoseContentDoesNotHashToItsHashIsRefusedAndNothingIsWrittenAsync`    | Fact | A chunk whose content does not hash to its hash is refused and nothing is written.      |
| `AChunkWhoseVectorIsNotOfTheCorpusWidthIsRefusedAsync`                       | Fact | A chunk whose vector is not of the corpus width is refused.                             |
| `AFileWhoseHeaderNamesAnotherSourceIsRefusedAndNothingIsWrittenAsync`        | Fact | A file whose header names another source is refused and nothing is written.             |
| `AFileOfAnotherFormatVersionIsRefusedAndNothingIsWrittenAsync`               | Fact | A file of another format version is refused and nothing is written.                     |
| `AHashInTwoFilesIsRefusedAndNothingIsWrittenAsync`                           | Fact | A hash in two files is refused and nothing is written.                                  |
| `AStrayFileInTheCorpusThatIsNotACorpusFileIsRefusedAndNothingIsWrittenAsync` | Fact | A stray file in the corpus that is not a corpus file is refused and nothing is written. |
| `AMissingCorpusDirectoryAndAnEmptyOneAreRefusedAsync`                        | Fact | A missing corpus directory and an empty one are refused.                                |
| `ACorpusFarSmallerThanTheTableIsRefusedUnlessForcedAsync`                    | Fact | A corpus far smaller than the table is refused unless forced.                           |
| `ACorpusOlderThanOneAlreadyAppliedIsRefusedUnlessForcedAsync`                | Fact | A corpus older than one already applied is refused unless forced.                       |
| `TheWholeDirectoryIsValidatedBeforeTheFirstWriteAsync`                       | Fact | The whole directory is validated before the first write.                                |
| `ADatabaseFailureIsRecordedAsACategoryAndItsTextAppearsNowhereAsync`         | Fact | A database failure is recorded as a category and its text appears nowhere.              |

### RagCorpusSyncRestrictedRoleTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncRestrictedRoleTests` — 1 test. Category: Service.

| Test                                                                                   | Kind | Verifies                                                                                       |
|----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `TheWholeSyncIncludingRemovalRunsAsTheRestrictedApplicationRoleWithNoDeleteGrantAsync` | Fact | The whole sync including removal runs as the restricted application role with no delete grant. |

### RagHashRepositoryTests

`Jube.Test.Service.Query.RagCorpusSync.RagHashRepositoryTests` — 4 tests. Category: Service.

| Test                                                                     | Kind | Verifies                                                                        |
|--------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `TheLatestAppliedRowIsReturnedWhenLaterRowsFailedOrAreStillRunningAsync` | Fact | The latest applied row is returned when later rows failed or are still running. |
| `NoAppliedRowIsReturnedWhenNothingHasBeenAppliedAsync`                   | Fact | No applied row is returned when nothing has been applied.                       |
| `ALogicallyDeletedRowIsNeverReturnedAsync`                               | Fact | A logically deleted row is never returned.                                      |
| `ProgressIsWrittenOnlyWhileTheRunIsRunningAsync`                         | Fact | Progress is written only while the run is running.                              |

### RagCorpusReaderTests

`Jube.Test.Rag.Reading.RagCorpusReaderTests` — 19 tests. Category: Unit.

| Test                                                                                         | Kind   | Verifies                                                                                                       |
|----------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------|
| `EveryFileIsReadAndTheEntriesKeepTheirFileSourceHashRouteDomainAndStateAndPendingAreCounted` | Fact   | Every file is read and the entries keep their file source hash route domain and state and pending are counted. |
| `ProgressReportsTheTotalFirstAndEndsWithEveryFileRead`                                       | Fact   | Progress reports the total first and ends with every file read.                                                |
| `AMissingOrEmptyDirectoryIsReportedAsMissing`                                                | Theory | A missing or empty directory is reported as missing.                                                           |
| `AChunkIsReadWithItsVectorWhenEmbeddedAndWithoutOneWhenPending`                              | Fact   | A chunk is read with its vector when embedded and without one when pending.                                    |
| `ChunksOfManyFilesAreReadBackInTheOrderTheyWereAskedFor`                                     | Fact   | Chunks of many files are read back in the order they were asked for.                                           |
| `AFileThatIsNotACorpusFileIsUnreadable`                                                      | Fact   | A file that is not a corpus file is unreadable.                                                                |
| `AFileWhoseHeaderNamesAnotherSourceIsUnreadable`                                             | Fact   | A file whose header names another source is unreadable.                                                        |
| `AFileOfAnotherWidthIsUnreadable`                                                            | Fact   | A file of another width is unreadable.                                                                         |
| `AChunkWhoseContentDoesNotHashToItsHashIsInvalid`                                            | Fact   | A chunk whose content does not hash to its hash is invalid.                                                    |
| `AnEmbeddedChunkWithNoVectorOrAPendingOneWithAVectorIsInvalid`                               | Fact   | An embedded chunk with no vector or a pending one with a vector is invalid.                                    |
| `AVectorOfTheWrongWidthOrWithAValueThatIsNotFiniteIsInvalid`                                 | Fact   | A vector of the wrong width or with a value that is not finite is invalid.                                     |
| `AHashInTwoFilesIsADuplicate`                                                                | Fact   | A hash in two files is a duplicate.                                                                            |
| `ReadingAChunkWhoseFileIsGoneIsUnreadableAndOneNoLongerInItsFileIsInvalid`                   | Fact   | Reading a chunk whose file is gone is unreadable and one no longer in its file is invalid.                     |
| `TheVectorTextIsTheInvariantFloatListWhateverTheCurrentCulture`                              | Fact   | The vector text is the invariant float list whatever the current culture.                                      |
| `TheVectorTextRoundTripsEveryFloatExactly`                                                   | Fact   | The vector text round trips every float exactly.                                                               |
| `AConfiguredDirectoryWinsAndARelativeOneIsTakenFromTheApplicationDirectory`                  | Fact   | A configured directory wins and a relative one is taken from the application directory.                        |
| `TheRagFolderBesideTheApplicationIsUsedWhenItExists`                                         | Fact   | The rag folder beside the application is used when it exists.                                                  |
| `TheRepositoryCorpusIsFoundByWalkingUpFromTheApplicationFolderWithNoCopy`                    | Fact   | The repository corpus is found by walking up from the application folder with no copy.                         |
| `WhenNothingIsFoundTheRagFolderBesideTheApplicationIsNamedSoTheFailureSaysWhere`             | Fact   | When nothing is found the rag folder beside the application is named so the failure says where.                |

### MigrationsHoldNoRagPayloadTests

`Jube.Test.Rag.MigrationsHoldNoRagPayloadTests` — 5 tests. Category: Unit.

The migrator no longer carries the corpus: the assembly embeds no MessagePack payload, the legacy loading migration and
loader are gone, no payload file is left under the migrations sources and the RAG library does not reference the
migrations project.

| Test                                                            | Kind | Verifies                                                                  |
|-----------------------------------------------------------------|------|---------------------------------------------------------------------------|
| `TheMigrationsAssemblyHoldsNoEmbeddedMessagePackPayload`        | Fact | The migrations assembly holds no embedded message pack payload.           |
| `TheMigrationsAssemblyIsSmallBecauseNothingBulkyIsEmbeddedInIt` | Fact | The migrations assembly is small because nothing bulky is embedded in it. |
| `NoMigrationLoadsTheRagCorpusAndTheLegacyLoaderTypesAreGone`    | Fact | No migration loads the rag corpus and the legacy loader types are gone.   |
| `NoPayloadFileRemainsUnderTheMigrationsSources`                 | Fact | No payload file remains under the migrations sources.                     |
| `TheRagLibraryDoesNotReferenceTheMigrationsProject`             | Fact | The rag library does not reference the migrations project.                |

### RagCorpusLoadingNoticeTests

`Jube.Test.Service.AskJoobyRagChunk.RagCorpusLoadingNoticeTests` — 17 tests. Category: Unit.

The sentence the SearchRag result carries while the corpus is not in step: present with nothing applied and while a run
is loading; absent once a run is applied, whatever chunks have no vector; never thrown from a failed read; read once for
many searches; given in the language of the request.

| Test                                                                      | Kind   | Verifies                                                                          |
|---------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `WithNothingAppliedTheSentenceSaysABackgroundJobIsLoadingThePastureAsync` | Fact   | With nothing applied the sentence says a background job is loading the pasture.   |
| `WhileRunningAndInsertingTheSentenceCarriesTheLoadedFigureAsync`          | Fact   | While running and inserting the sentence carries the loaded figure.               |
| `ARunningRunPastItsInsertsCarriesTheNothingAppliedSentenceAsync`          | Fact   | A running run whose inserts are done carries the nothing applied sentence.        |
| `WhileRunningBeforeAnythingIsPlannedTheSentenceHasNoFigureAsync`          | Fact   | While running before anything is planned the sentence has no figure.              |
| `AnAppliedRunWithChunksWithoutAVectorCarriesNoSentenceAsync`              | Fact   | An applied run carries no sentence even when chunks have no vector in the corpus. |
| `AnAppliedRunWithNothingOutstandingCarriesNoSentenceAsync`                | Fact   | An applied run with nothing outstanding carries no sentence.                      |
| `AFailedReadCarriesNoSentenceAndDoesNotThrowAsync`                        | Fact   | A failed read carries no sentence and does not throw.                             |
| `AReadThatNeverReturnsIsGivenUpOnAndCarriesNoSentenceAsync`               | Fact   | A read that never returns is given up on and carries no sentence.                 |
| `TheStateIsReadOnceForManySearchesAndAgainWhenTheCacheExpiresAsync`       | Fact   | The state is read once for many searches and again when the cache expires.        |
| `AFailedReadIsCachedSoAnUnwellDatabaseIsNotReadOnEverySearchAsync`        | Fact   | A failed read is cached so an unwell database is not read on every search.        |
| `TheSentenceIsGivenInTheCurrentUiCultureAsync`                            | Theory | The sentence is given in the current ui culture.                                  |
| `TheSearchToolAddsTheSentenceAfterItsResultAndStillReturnsTheBitesAsync`  | Fact   | The search tool adds the sentence after its result and still returns the bites.   |
| `TheSearchToolAddsTheSentenceToAnEmptyResultTooAsync`                     | Fact   | The search tool adds the sentence to an empty result too.                         |
| `TheSearchToolAddsNothingWhenTheCorpusIsInStepAsync`                      | Fact   | The search tool adds nothing when the corpus is in step.                          |
| `TheSearchStillReturnsItsBitesWhenTheStateReadThrowsAsync`                | Fact   | The search still returns its bites when the state read throws.                    |
| `TheSearchStillReturnsItsBitesWhenAClientThrowsFromItsNoticeAsync`        | Fact   | The search still returns its bites when a client throws from its notice.          |
| `ManySearchesInOneTurnReadTheStateOnceAsync`                              | Fact   | Many searches in one turn read the state once.                                    |

### AskJoobyRagCorpusResourceLocalisationTests

`Jube.Test.Service.AskJoobyRagChunk.AskJoobyRagCorpusResourceLocalisationTests` — 2 tests. Category: Unit.

The two sentences of the loading notice exist in all nine locales with the same keys and figures, translated and not
copied.

| Test                                                                           | Kind   | Verifies                                                                                        |
|--------------------------------------------------------------------------------|--------|-------------------------------------------------------------------------------------------------|
| `TheEnglishFileHoldsExactlyTheKeysTheCodeNamesAndEachSaysTheCudIsNotChewedYet` | Fact   | The english file holds exactly the keys the code names and each says the cud is not chewed yet. |
| `EveryLanguageHasTheSameKeysAndPlaceholdersAsEnglishAndIsTranslatedNotCopied`  | Theory | Every language has the same keys and placeholders as english and is translated not copied.      |

### RagHashLatestStateTests

`Jube.Test.Service.Query.RagCorpusSync.RagHashLatestStateTests` — 4 tests. Category: Service. Collection: Database.

The single read behind the loading notice, and the golden stamp: the latest running or applied run ignores failed and
deleted rows, and the RagBuild stamp is the leading twelve characters of the latest applied directory digest.

| Test                                                                               | Kind | Verifies                                                                                  |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `TheLatestRunningOrAppliedRowIgnoresFailedAndDeletedRowsAsync`                     | Fact | The latest running or applied row ignores failed and deleted rows.                        |
| `TheGoldenStampIsNoneWhenNothingIsAppliedAsync`                                    | Fact | The golden stamp is none when nothing is applied.                                         |
| `TheGoldenStampIsTheLeadingTwelveCharactersOfTheLatestAppliedDirectoryDigestAsync` | Fact | The golden stamp is the leading twelve characters of the latest applied directory digest. |
| `TheGoldenStampIsTheSameForEveryInstallationOfOneCorpusAsync`                      | Fact | The golden stamp is the same for every installation of one corpus.                        |

## The entity relationship diagrams

Tests of the relationship catalogue and of the Mermaid `erDiagram` blocks and join lines that replace the diagram
markers on the schema pages. The unit tests need no database. `MermaidStrictCheck` is the structural check every
generated block must pass: the first line, balanced entity blocks, valid entity identifiers and attribute types, valid
cardinality tokens, and every relationship naming a declared entity. No Mermaid parser is available offline in the
repository, so the check is the specification the blocks are held to.

### NameInferenceTests

`Jube.Test.Schema.Diagrams.NameInferenceTests` — 18 tests. Category: Unit.

Inference of relationships from column names, the orientation of mapped joins and the cases where the direction is
unknown.

| Test                                                                                               | Kind   | Verifies                                                                                                             |
|----------------------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------------------------|
| `AnIntegerColumnNamedForExactlyOneTableWithAnIntegerIdKeyIsInferredAndLabelledByName`              | Fact   | An integer column named for exactly one table with an integer id key is inferred and labelled by name.               |
| `AnEnumerationColumnSuchAsStatusIdProducesNothingEvenWhenItIsAnIntegerColumnEndingInId`            | Fact   | An enumeration column such as status id produces nothing even when it is an integer column ending in id.             |
| `ADeclaredForeignKeyIsNotRepeatedAsAByNameJoin`                                                    | Fact   | A declared foreign key is not repeated as a by name join.                                                            |
| `AJoinMappedInCodeIsNotRepeatedAsAByNameJoin`                                                      | Fact   | A join mapped in code is not repeated as a by name join.                                                             |
| `TwoTablesThatDifferOnlyByCaseMakeTheNameAmbiguousSoNothingIsInferredAndItIsCounted`               | Fact   | Two tables that differ only by case make the name ambiguous so nothing is inferred and it is counted.                |
| `AColumnNamedForItsOwnTableIsAmbiguousAndLeftOut`                                                  | Fact   | A column named for its own table is ambiguous and left out.                                                          |
| `ThePrimaryKeyOfATableNamedForAnotherTableIsLeftOutBecauseItMayBeItsOwnIdentity`                   | Fact   | The primary key of a table named for another table is left out because it may be its own identity.                   |
| `ATableWhoseKeyIsNotASingleIntegerColumnNamedIdIsNeverTheTargetOfAByNameJoin`                      | Theory | A table whose key is not a single integer column named id is never the target of a by name join.                     |
| `ATextColumnEndingInIdThatMatchesATableIsNotInferred`                                              | Fact   | A text column ending in id that matches a table is not inferred.                                                     |
| `AGuidColumnIsNeverInferred`                                                                       | Fact   | A guid column is never inferred.                                                                                     |
| `ASelfReferenceThatIsDeclaredIsOneRelationshipFromATableToItself`                                  | Fact   | A self reference that is declared is one relationship from a table to itself.                                        |
| `ACompositeDeclaredKeyIsOneRelationshipWithBothColumnPairsInOneJoinLine`                           | Fact   | A composite declared key is one relationship with both column pairs in one join line.                                |
| `ADeclaredKeyOnAUniqueColumnIsOneToOneWithTheDirectionKnown`                                       | Fact   | A declared key on a unique column is one to one with the direction known.                                            |
| `AMappedJoinWhereOnlyOneSideIsUniqueIsOrientedFromTheUniqueSideAndTheDirectionIsKnown`             | Fact   | A mapped join where only one side is unique is oriented from the unique side and the direction is known.             |
| `AMappedJoinWhereNeitherSideIsUniqueHasNoDirectionNoCardinalityAndTheSameOrientationFromEitherEnd` | Fact   | A mapped join where neither side is unique has no direction no cardinality and the same orientation from either end. |
| `AMappedJoinWhereBothSidesAreUniqueIsOneToOneWithTheDirectionUnknown`                              | Fact   | A mapped join where both sides are unique is one to one with the direction unknown.                                  |
| `ATableDeniedToDynamicSqlStillHasItsRelationshipsAndTheGraphRemembersItIsDenied`                   | Fact   | A table denied to dynamic sql still has its relationships and the graph remembers it is denied.                      |
| `TheCatalogueIsInTheSameOrderWhateverOrderTheTablesWereDeclaredIn`                                 | Fact   | The catalogue is in the same order whatever order the tables were declared in.                                       |

### MermaidIdentifierTests

`Jube.Test.Schema.Diagrams.MermaidIdentifierTests` — 10 tests. Category: Unit.

The mapping of table names, however hostile, to Mermaid entity identifiers and back to the quoted table name.

| Test                                                                              | Kind   | Verifies                                                                                            |
|-----------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `EveryEntityNameIsAPlainIdentifierWhateverTheTableIsCalled`                       | Fact   | Every entity name is a plain identifier whatever the table is called.                               |
| `NoTwoTablesShareAnEntityNameEvenWhenTheyDifferOnlyByCaseOrSanitiseToTheSameText` | Fact   | No two tables share an entity name even when they differ only by case or sanitise to the same text. |
| `TheMappingDoesNotDependOnTheOrderTheTablesAreGivenIn`                            | Fact   | The mapping does not depend on the order the tables are given in.                                   |
| `AValidNameIsKeptAsItIsAndTheFirstOfTwoNamesThatDifferOnlyByCaseKeepsItsName`     | Fact   | A valid name is kept as it is and the first of two names that differ only by case keeps its name.   |
| `AReservedWordIsNeverUsedAsAnEntityName`                                          | Theory | A reserved word is never used as an entity name.                                                    |
| `ANameStartingWithADigitOrHoldingSpacesAndQuotesIsMadeSafe`                       | Fact   | A name starting with a digit or holding spaces and quotes is made safe.                             |
| `ATooLongNameIsShortenedWithADigestSoTwoLongNamesWithTheSameStartStayDistinct`    | Fact   | A too long name is shortened with a digest so two long names with the same start stay distinct.     |
| `AnAttributeNameWithOddCharactersIsMadeSafeAndALabelCannotCloseItsOwnQuotes`      | Fact   | An attribute name with odd characters is made safe and a label cannot close its own quotes.         |
| `TheSameNamesGiveTheSameMappingEveryTime`                                         | Fact   | The same names give the same mapping every time.                                                    |
| `AnEmptyTableListGivesAnEmptyMappingThatThrowsForAnUnknownTable`                  | Fact   | An empty table list gives an empty mapping that throws for an unknown table.                        |

### MermaidTypeTests

`Jube.Test.Schema.Diagrams.MermaidTypeTests` — 2 tests. Category: Unit.

The rendering of database column types in the form Mermaid accepts.

| Test                                                             | Kind   | Verifies                                                                   |
|------------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `ADatabaseTypeIsRenderedInAFormMermaidAccepts`                   | Theory | A database type is rendered in a form mermaid accepts.                     |
| `EveryMappedTypeMatchesTheShapeMermaidAcceptsForAnAttributeType` | Theory | Every mapped type matches the shape mermaid accepts for an attribute type. |

### DiagramRenderingTests

`Jube.Test.Schema.Diagrams.DiagramRenderingTests` — 19 tests. Category: Unit.

The table, area and overview diagrams and the join lines that accompany them, built from small synthetic schemas,
including hostile names, the neighbourhood cap, tables denied to dynamic SQL and joins of unknown direction.

| Test                                                                                           | Kind | Verifies                                                                                                          |
|------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------|
| `ATableWithOneDeclaredRelationshipGetsADiagramOfItselfAndItsNeighbourWithKeysAndALabelledLine` | Fact | A table with one declared relationship gets a diagram of itself and its neighbour with keys and a labelled line.  |
| `ADottedLineMarksAJoinTheDatabaseDoesNotDeclare`                                               | Fact | A dotted line marks a join the database does not declare.                                                         |
| `ATableWithNoRelationshipsGetsNoDiagramAndSaysSo`                                              | Fact | A table with no relationships gets no diagram and says so.                                                        |
| `AHubDrawsOnlyTheCapOfItsNeighboursWhileEveryJoinStaysInTheJoinList`                           | Fact | A hub draws only the cap of its neighbours while every join stays in the join list.                               |
| `ATableWithFewerNeighboursThanTheCapDrawsAllOfThemAndOmitsNothing`                             | Fact | A table with fewer neighbours than the cap draws all of them and omits nothing.                                   |
| `WhenTheCapForcesAChoiceDeclaredNeighboursAreDrawnBeforeOthersWhateverTheirNames`              | Fact | When the cap forces a choice declared neighbours are drawn before others whatever their names.                    |
| `ASpokeSeesOnlyTheHubAndTheHubIsDrawnWithJustTheJoinColumnsAndItsKey`                          | Fact | A spoke sees only the hub and the hub is drawn with just the join columns and its key.                            |
| `ASelfReferenceIsDrawnAsALineFromTheTableToItselfAndIsNotCountedAsANeighbour`                  | Fact | A self reference is drawn as a line from the table to itself and is not counted as a neighbour.                   |
| `HostileTableNamesProduceWellFormedDiagramsAndTheMappingToTheQuotedNameIsStated`               | Fact | Hostile table names produce well formed diagrams and the mapping to the quoted name is stated.                    |
| `TablesThatDifferOnlyByCaseKeepDistinctEntityNamesInTheSameDiagram`                            | Fact | Tables that differ only by case keep distinct entity names in the same diagram.                                   |
| `ATableDeniedToDynamicSqlIsMarkedOnTheDiagramTheJoinLinesAndInAnOwnSentenceOnBothPages`        | Fact | A table denied to dynamic sql is marked on the diagram the join lines and in an own sentence on both pages.       |
| `AJoinWhoseDirectionTheKeysDoNotShowIsListedSeparatelyAndDrawnWithNoCardinalityClaim`          | Fact | A join whose direction the keys do not show is listed separately and drawn with no cardinality claim.             |
| `TheAreaDiagramHoldsEveryTableOfTheAreaAndOneBareStubForEachTableAtTheFarEndOfALeavingJoin`    | Fact | The area diagram holds every table of the area and one bare stub for each table at the far end of a leaving join. |
| `AnAreaWithMoreLeavingJoinsThanItsCapDrawsTheCapAndTheJoinListStillHoldsThemAll`               | Fact | An area with more leaving joins than its cap draws the cap and the join list still holds them all.                |
| `TheOverviewDrawsOneLinePerPairOfAreasWithTheNumberOfJoinsAndNoCardinality`                    | Fact | The overview draws one line per pair of areas with the number of joins and no cardinality.                        |
| `TheAreaFolderNameOfTheGraphAreaIsRenamedSoItIsNeverAReservedWord`                             | Fact | The area folder name of the graph area is renamed so it is never a reserved word.                                 |
| `PagesAreIdenticalWhateverOrderTheTablesAreDeclaredIn`                                         | Fact | Pages are identical whatever order the tables are declared in.                                                    |
| `TheDiagramsAreNotSqlSoTheReaderThatFoldsPagesBackToTheSchemaIgnoresThemCleanly`               | Fact | The diagrams are not sql so the reader that folds pages back to the schema ignores them cleanly.                  |
| `ATableNameThatLooksLikeLiquidDoesNotBreakTheRawWrapperOrTheDiagram`                           | Fact | A table name that looks like liquid does not break the raw wrapper or the diagram.                                |

### ErdRealSchemaTests

`Jube.Test.Schema.Diagrams.ErdRealSchemaTests` — 12 tests. Category: Unit.

The diagrams and join lines of the real schema: pinned relationship counts, every join on both pages, well-formed
diagrams, the cap, the denied marking and the agreement of the overview and area diagrams with the table pages.

| Test                                                                                               | Kind | Verifies                                                                                                                |
|----------------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------|
| `TheRelationshipsOfTheRealSchemaByOriginAndByDirectionArePinned`                                   | Fact | The relationships of the real schema by origin and by direction are pinned.                                             |
| `NoRelationshipIsListedTwiceAndEveryOneJoinsTwoTablesThatHaveAPage`                                | Fact | No relationship is listed twice and every one joins two tables that have a page.                                        |
| `EveryRelationshipInTheCatalogueAppearsAsAnExactJoinLineOnBothTablesPages`                         | Fact | Every relationship in the catalogue appears as an exact join line on both tables pages.                                 |
| `EveryMermaidBlockOnEveryPageIsWellFormedAndNamesOnlyEntitiesThatStandForATableOrAnArea`           | Fact | Every mermaid block on every page is well formed and names only entities that stand for a table or an area.             |
| `TheNeighbourhoodOfEveryTableHoldsExactlyItsDirectRelationsAndNeverMoreThanTheCapOfNeighbours`     | Fact | The neighbourhood of every table holds exactly its direct relations and never more than the cap of neighbours.          |
| `EveryTableThatHitsTheCapSaysHowManyRelatedTablesTheDiagramLeavesOutAndPointsToTheJoinLists`       | Fact | Every table that hits the cap says how many related tables the diagram leaves out and points to the join lists.         |
| `ARelationshipsSectionOfOrdinarySizeStaysWithinOneChunk`                                           | Fact | A relationships section of ordinary size stays within one chunk.                                                        |
| `EveryJoinThatReachesATableDeniedToDynamicSqlSaysSoOnBothPagesAndEveryDiagramWithThatTableMarksIt` | Fact | Every join that reaches a table denied to dynamic sql says so on both pages and every diagram with that table marks it. |
| `TheOverviewDiagramAggregatesExactlyTheJoinsThatCrossAreasAndAgreesWithTheListOnTheSamePage`       | Fact | The overview diagram aggregates exactly the joins that cross areas and agrees with the list on the same page.           |
| `EveryAreaDiagramDrawsTheJoinsWithinTheAreaAndTheLeavingJoinsUpToItsCapWhileItsListHoldsAll`       | Fact | Every area diagram draws the joins within the area and the leaving joins up to its cap while its list holds all.        |
| `TheRelationshipPartOfThePagesIsTheSameEveryTimeTheyAreBuilt`                                      | Fact | The relationship part of the pages is the same every time they are built.                                               |
| `TheOverviewExplainsTheByNameLabelAndNoPageStillCarriesAnUnfilledDiagramMarker`                    | Fact | The overview explains the by name label and no page still carries an unfilled diagram marker.                           |

### RagCorpusSyncEndToEndTests

`Jube.Test.Service.Query.RagCorpusSync.RagCorpusSyncEndToEndTests` — 1 test. Category: Service.

The whole path against a scratch schema, a corpus built by the generator from a small tree, and a stub engine: build,
load without vectors, embed at build time, load again, in step, change one source, embed only its new chunks, converge,
and the sentence the search carries at each stage.

| Test                                                                                          | Kind | Verifies                                                                                                                                                                                                                                         |
|-----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ABuiltCorpusIsLoadedThenEmbeddedAtBuildTimeReloadedAndConvergedAfterAChangeToOneSourceAsync` | Fact | A built corpus is loaded without vectors, embedded at build time, reloaded with every vector, in step on restart, and after a change to one source only that source's file changes, only its new chunks are embedded and the next run converges. |

### AskJoobyEmbeddingEngineResolverTests

`Jube.Test.DynamicEnvironment.AskJoobyEmbeddingEngineResolverTests` — 6 tests. Category: Unit.

The one function that decides which embedding engine the platform and the build-time corpus embedding use.

| Test                                                                                         | Kind | Verifies                                                                                                                                                           |
|----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `OnlyTheChatKeySetGivesTheTaskTheInheritedKeyAndTheEndpointTheRuntimeUses`                   | Fact | Only the chat key set gives the task the inherited key and the endpoint the runtime uses.                                                                          |
| `ExplicitEmbeddingSettingsWinOverTheChatSettings`                                            | Fact | Explicit embedding settings win over the chat settings.                                                                                                            |
| `NothingSetLeavesTheKeyEmptyAndTheEngineNotConfigured`                                       | Fact | Nothing set leaves the key empty and the engine not configured.                                                                                                    |
| `EmptyVariablesAreTreatedAsUnsetSoACompositionThatPassesThemChangesNothing`                  | Fact | Empty variables are treated as unset so a composition that passes them changes nothing.                                                                            |
| `ABlankEmbeddingEndpointOrModelFallsBackTheWayTheRuntimeAlwaysHas`                           | Fact | A blank embedding endpoint or model falls back the way the runtime always has.                                                                                     |
| `TheRuntimeAndTheBuildResolveTheEngineThroughThisOneFunctionAndNoSecondCopyOfTheRulesExists` | Fact | The runtime and the build-time embedding resolve the engine through this one function, the corpus sync task resolves none, and no second copy of the rules exists. |

### SchemaLookupBuildTests

`Jube.Test.Schema.Lookup.SchemaLookupBuildTests` — 4 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                        |
|-------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `TheSharedIndexIsBuiltOnceWhateverNumberOfCallersAskAtTheSameTimeAsync` | Fact | The shared index is built once whatever number of callers ask at the same time. |
| `ConcurrentQueriesGiveTheSameAnswersAsASingleThread`                    | Fact | Concurrent queries give the same answers as a single thread.                    |
| `TwoSeparateBuildsAnswerEveryTableAndEveryJoinPathIdentically`          | Fact | Two separate builds answer every table and every join path identically.         |
| `TheBuildRunsFromTheClassesAloneAndIsReportedForTheRecord`              | Fact | The build runs from the classes alone and is reported for the record.           |

### SchemaLookupJoinPathTests

`Jube.Test.Schema.Lookup.SchemaLookupJoinPathTests` — 19 tests. Category: Unit.

| Test                                                                                            | Kind | Verifies                                                                                                         |
|-------------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------------------|
| `AdjacentTablesAreOneStepWithTheExactJoinLine`                                                  | Fact | Adjacent tables are one step with the exact join line.                                                           |
| `TwoStepsApartIsTheHandCheckedChain`                                                            | Fact | Two steps apart is the hand checked chain.                                                                       |
| `ThreeStepsApartIsTheHandCheckedChainAndTheTextCarriesEveryExactLine`                           | Fact | Three steps apart is the hand checked chain and the text carries every exact line.                               |
| `ThePathIsTheSameInBothDirectionsReversed`                                                      | Fact | The path is the same in both directions reversed.                                                                |
| `ATableToItselfIsZeroStepsAndNotAnError`                                                        | Fact | A table to itself is zero steps and not an error.                                                                |
| `TablesWithNoChainWithinTheLimitAreSaidToHaveNoPath`                                            | Fact | Tables with no chain within the limit are said to have no path.                                                  |
| `APathThroughATableDynamicSqlMayNotReadSaysSoOnTheStepAndInAWarning`                            | Fact | A path through a table dynamic sql may not read says so on the step and in a warning.                            |
| `APathNotThroughADeniedTableCarriesNoWarning`                                                   | Fact | A path not through a denied table carries no warning.                                                            |
| `WhenLengthsTieTheDeclaredRouteIsPreferredToTheMappedRouteAndToTheByNameRoute`                  | Fact | When lengths tie the declared route is preferred to the mapped route and to the by name route.                   |
| `AShorterByNameRouteBeatsALongerDeclaredRoute`                                                  | Fact | A shorter by name route beats a longer declared route.                                                           |
| `EqualCostRoutesAreBrokenByTableNameSoTheAnswerIsIdenticalEveryTime`                            | Fact | Equal cost routes are broken by table name so the answer is identical every time.                                |
| `TwoJoinsBetweenTheSameTablesGiveTheStrongerAndNameTheOther`                                    | Fact | Two joins between the same tables give the stronger and name the other.                                          |
| `TheLongestPathIsSixStepsAndASeventhIsNoPath`                                                   | Fact | The longest path is six steps and a seventh is no path.                                                          |
| `ATableWithNoJoinsAtAllHasNoPathToAnything`                                                     | Fact | A table with no joins at all has no path to anything.                                                            |
| `AnUnknownEndIsReportedWithSuggestionsAndIsNeverGuessed`                                        | Fact | An unknown end is reported with suggestions and is never guessed.                                                |
| `ACaseInsensitiveNameIsMatchedAndTheExactNameIsUsedInTheAnswer`                                 | Fact | A case insensitive name is matched and the exact name is used in the answer.                                     |
| `EveryRelationshipOfTheCatalogueIsItselfAOneStepPathInEitherDirectionUnlessAStrongerJoinExists` | Fact | Every relationship of the catalogue is itself a one step path in either direction unless a stronger join exists. |
| `ASelfJoinIsNeverUsedAsAStepOfAPath`                                                            | Fact | A self join is never used as a step of a path.                                                                   |
| `AnEmptyOrMissingNameIsNoSuchTable`                                                             | Fact | An empty or missing name is no such table.                                                                       |

### SchemaLookupNamesTests

`Jube.Test.Schema.Lookup.SchemaLookupNamesTests` — 9 tests. Category: Unit.

| Test                                                                  | Kind | Verifies                                                                            |
|-----------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `AnExactNameIsMatchedFirstAndSaysNothingAboutCase`                    | Fact | An exact name is matched first and says nothing about case.                         |
| `ADifferentCaseIsMatchedAndTheAnswerSaysWhichExactNameToUse`          | Fact | A different case is matched and the answer says which exact name to use.            |
| `AQuotedNameIsAcceptedBecauseThatIsHowSqlWritesIt`                    | Fact | A quoted name is accepted because that is how sql writes it.                        |
| `ANearMissIsAnsweredWithTheNearestNamesAndNothingIsGuessed`           | Fact | A near miss is answered with the nearest names and nothing is guessed.              |
| `APartOfANameSuggestsTheTablesThatContainItShortestFirst`             | Fact | A part of a name suggests the tables that contain it shortest first.                |
| `ANameLikeNothingSaysSoWithoutInventingSuggestions`                   | Fact | A name like nothing says so without inventing suggestions.                          |
| `SuggestionsAreDeterministicAndAtMostFive`                            | Fact | Suggestions are deterministic and at most five.                                     |
| `TheEditDistanceIsTheUsualOneAndIgnoresCase`                          | Fact | The edit distance is the usual one and ignores case.                                |
| `TwoTablesThatDifferOnlyByCaseAreAmbiguousWhenAskedForInTheWrongCase` | Fact | Two tables that differ only by case are ambiguous when asked for in the wrong case. |

### SchemaLookupRelationsTests

`Jube.Test.Schema.Lookup.SchemaLookupRelationsTests` — 10 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                             |
|------------------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------------------|
| `ARelationsAnswerForAHubTableIsExactlyTheCataloguesSetForThatTableWithNoneLeftOut` | Theory | A relations answer for a hub table is exactly the catalogues set for that table with none left out.  |
| `EveryRelationshipOfTheCatalogueIsReturnedFromBothOfItsTables`                     | Fact   | Every relationship of the catalogue is returned from both of its tables.                             |
| `TheHeaderCountsTheJoinsByHowEachIsKnownAndTheTotalAgreesWithTheLines`             | Fact   | The header counts the joins by how each is known and the total agrees with the lines.                |
| `TheLinesAreOrderedDeclaredThenMappedThenByNameAndThenByTheOtherTable`             | Fact   | The lines are ordered declared then mapped then by name and then by the other table.                 |
| `ADeniedTableIsAnsweredAsDeniedAndNeverHidden`                                     | Fact   | A denied table is answered as denied and never hidden.                                               |
| `ATableThatDynamicSqlMayReadIsNotMarkedAndShowsTheCallersAccessNoteWhenOneIsGiven` | Fact   | A table that dynamic sql may read is not marked and shows the callers access note when one is given. |
| `ATableWithTwoJoinsToTheSameTableReturnsBothAndASelfJoinIsReturnedOnce`            | Fact   | A table with two joins to the same table returns both and a self join is returned once.              |
| `ATableWithNoJoinsSaysSoPlainlyAndAPartitionPointsAtItsParent`                     | Fact   | A table with no joins says so plainly and a partition points at its parent.                          |
| `TheAnswerIsIdenticalOnEveryCall`                                                  | Fact   | The answer is identical on every call.                                                               |
| `EveryJoinLineIsAConditionOfExistingColumns`                                       | Fact   | Every join line is a condition of existing columns.                                                  |

### SchemaLookupTableTests

`Jube.Test.Schema.Lookup.SchemaLookupTableTests` — 7 tests. Category: Unit.

| Test                                                                       | Kind | Verifies                                                                                 |
|----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `TheTableAnswerEqualsTheDescriptionForEveryTableOfTheSchema`               | Fact | The table answer equals the description for every table of the schema.                   |
| `TheDocumentedExampleCarriesExactTypesDefaultsAndTheKeysOfCaseWorkflow`    | Fact | The documented example carries exact types defaults and the keys of case workflow.       |
| `APartitionedTableListsItsPartitionsAndAPartitionNamesItsParentAndBound`   | Fact | A partitioned table lists its partitions and a partition names its parent and bound.     |
| `ADeniedTableIsAnsweredAsDeniedWithItsColumnsStillGiven`                   | Fact | A denied table is answered as denied with its columns still given.                       |
| `TheCallersAccessNoteReplacesTheGenericLineForATableNotOnTheProtectedList` | Fact | The callers access note replaces the generic line for a table not on the protected list. |
| `EveryTableTheDescriptionHoldsIsAnsweredIncludingPartitionChildren`        | Fact | Every table the description holds is answered including partition children.              |
| `ADeniedFlagIsExactlyTheValidatorsOwnAnswerForEveryTable`                  | Fact | A denied flag is exactly the validators own answer for every table.                      |
