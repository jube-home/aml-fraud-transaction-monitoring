---
layout: default
title: Exhaustive Uploaded Datasets
nav_order: 9
parent: Exhaustive Adaptation
grand_parent: Configuration
---

# Exhaustive uploaded datasets

An Exhaustive instance normally trains and recalls against live transaction data accumulated through the entity analysis
model. This page covers the other path: uploading a static CSV or JSON file as the instance's data source, for offline
exploration, training against a historical extract, or demonstrating a model without a live feed.

## Where it lives

- Parsing and profiling: `Jube.Analytics/Datasets/` (`DatasetCsvParser`, `DatasetJsonParser`, `DatasetContentSniffer`,
  `DatasetProfile`, `DatasetColumnAccumulator`, `Models/DatasetLimits.cs`, `Models/DatasetMappingInput.cs`). This project has no dependency on
  `Jube.Data` and knows nothing about Postgres — it only turns a byte stream into rows, a column profile and a list of
  mapping warnings.
- Storage and the upload/confirm workflow: `Jube.Service/Repository/ExhaustiveInstanceDataset/`
  (`ExhaustiveInstanceDatasetService`, `ExhaustiveInstanceDatasetMapper`, `HashingStream`).
- The row store itself: `Jube.Data/Repository/ExhaustiveInstanceDatasetRepository.cs`, behind the
  `IDatasetStore` interface (`Jube.Data/Repository/Interfaces/IDatasetStore.cs`).
- HTTP surface: `Jube.App/Endpoints/ExhaustiveInstanceDatasetEndpoints.cs`: `GET /api/ExhaustiveInstanceDataset` lists the
  datasets of both formats, and each format has its own routes under `/api/ExhaustiveInstanceCsv` and
  `/api/ExhaustiveInstanceJson` (list, get by id, `Upload`, `Confirm` and delete) that the panel calls directly.
- The Exhaustive page's dataset panel, titled Training dataset: `Jube.App/Vue/src/dataset/DatasetUpload.vue`, with its API
  calls and column model in `Jube.App/Vue/src/dataset/`.

## Upload, map, confirm

1. **Upload.** Choosing Upload a dataset in the panel posts the file (`.csv`, `.txt` or `.json`) to
   `/api/ExhaustiveInstanceCsv/Upload` or `/api/ExhaustiveInstanceJson/Upload`. `DatasetContentSniffer` and the relevant
   parser read it as a stream — `DatasetCountingStream` enforces the configured row and byte ceilings (`DatasetLimits`)
   without buffering the whole file — and return a profile: the column names, an inferred
   `DatasetProcessingTypes` guess per column, a handful of distinct sample values, and a `DatasetParseReport` of rows
   skipped or truncated.
2. **Map.** The columns grid lets the user include or leave out each column, name its variable and confirm or override its
   processing type (Payload, Dictionary, TTL counter, Sanction, Abstraction or Abstraction calculation) and, for
   categorical columns, see the distinct values (Show the distinct values) `DatasetColumnAccumulator` collected while
   scanning. Nothing is written to the instance yet — the parsed rows and the proposed mapping sit behind an
   `ExhaustiveInstanceDatasetDto`/`ExhaustiveInstanceDatasetMappingDto` pair identified by the dataset's own id.
3. **Confirm.** Confirm mapping calls `PUT .../Confirm`, and `ExhaustiveInstanceDatasetService.ConfirmAsync` takes the
   (possibly edited) column mapping, validates it and stores it with the dataset, which then shows in the Dataset list
   of the panel. The panel hands the confirmed dataset's reference to the Exhaustive instance record being edited; saving
   the instance with the data source Uploaded dataset sets its `ExhaustiveInstanceCsvId` or `ExhaustiveInstanceJsonId`
   (whichever format was uploaded) and `DataSourceId`. From that point the instance trains and recalls against the
   uploaded rows exactly as it would against a live feed, through the same sampling and training stages.

A dataset can be replaced (upload a new file, confirm it, and the instance's `ExhaustiveInstanceCsvId` /
`ExhaustiveInstanceJsonId` moves to the new one) or removed (`DELETE /api/ExhaustiveInstanceCsv/{id}` or `/api/ExhaustiveInstanceJson/{id}`, which the
panel's Delete button calls, and which is refused while an Exhaustive adaptation that uses the dataset is still training), returning the instance to whatever data source it had before.

## See also

[Exhaustive data sources](ExhaustiveDataSources.md) covers how `DataSourceId` picks between a live archive feed, the
demo generator and an uploaded dataset, and what Preservation does with an uploaded dataset's rows on export and import.
