---
layout: default
title: Exhaustive Tables
nav_order: 7
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Exhaustive Tables

Exhaustive search instances, their data, trials, variables, histograms and promoted models. The Exhaustive area of the database schema has 30 tables.

## Exhaustive table list

- [ExhaustiveInstanceCsv](ExhaustiveInstanceCsv.md)
- [ExhaustiveInstanceCsvRow](ExhaustiveInstanceCsvRow.md)
- [ExhaustiveInstanceDatasetUpload](ExhaustiveInstanceDatasetUpload.md): One row for each file or JSON body uploaded as an Exhaustive training dataset.
- [ExhaustiveInstanceDatasetUploadFile](ExhaustiveInstanceDatasetUploadFile.md): The bytes of an uploaded Exhaustive training dataset, held only while its upload is pending or running.
- [ExhaustiveInstanceJson](ExhaustiveInstanceJson.md)
- [ExhaustiveInstanceJsonRow](ExhaustiveInstanceJsonRow.md)
- [ExhaustiveSearchInstance](ExhaustiveSearchInstance.md): One Exhaustive model: a neural network searched for automatically over the model's own data, carrying where its training data comes from, the filter and anomaly settings it was given, how far training has got and the score of the best topology found.
- [ExhaustiveSearchInstanceCategoricalField](ExhaustiveSearchInstanceCategoricalField.md): A categorical payload field one hot encoded for an Exhaustive model, with the vocabulary of levels it was fitted against.
- [ExhaustiveSearchInstanceData](ExhaustiveSearchInstanceData.md): The prepared training matrix for an Exhaustive model: the dependent value, the anomaly score and the independent values for one row, after filtering, normalisation and sampling.
- [ExhaustiveSearchInstancePrescriptionHistogram](ExhaustiveSearchInstancePrescriptionHistogram.md): The distribution of one variable of a promoted Exhaustive model, binned, which is what the prescription display is drawn from.
- [ExhaustiveSearchInstancePromotedTrialInstance](ExhaustiveSearchInstancePromotedTrialInstance.md): The trial that was promoted to be the live Exhaustive model, with its confusion matrix, its score, the serialised network and everything about how its probabilities were calibrated and why.
- [ExhaustiveSearchInstancePromotedTrialInstancePredictedActual](ExhaustiveSearchInstancePromotedTrialInstancePredictedActual.md): Predicted against actual for one row under the promoted model, which is what the calibration and performance plots are drawn from.
- [ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar](ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar.md): The input values behind one predicted against actual row, so an individual prediction can be explained.
- [ExhaustiveSearchInstancePromotedTrialInstanceRoc](ExhaustiveSearchInstancePromotedTrialInstanceRoc.md): The receiver operating characteristic of the promoted model: the confusion matrix at each threshold.
- [ExhaustiveSearchInstancePromotedTrialInstanceSensitivity](ExhaustiveSearchInstancePromotedTrialInstanceSensitivity.md): How sensitive the promoted model is to each of its variables, with the rank that orders them, which is the closest thing the model has to a variable importance.
- [ExhaustiveSearchInstancePromotedTrialInstanceVariable](ExhaustiveSearchInstancePromotedTrialInstanceVariable.md): The population statistics of one variable as the promoted model holds them, which is what its values are normalised against at recall.
- [ExhaustiveSearchInstanceTrialInstance](ExhaustiveSearchInstanceTrialInstance.md): One candidate topology tried during an Exhaustive search, with its score and the serialised network.
- [ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial](ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial.md): One activation function tried for a candidate topology.
- [ExhaustiveSearchInstanceTrialInstanceSensitivity](ExhaustiveSearchInstanceTrialInstanceSensitivity.md): How sensitive one candidate topology is to one of its variables.
- [ExhaustiveSearchInstanceTrialInstanceTopologyTrial](ExhaustiveSearchInstanceTrialInstanceTopologyTrial.md): One layer and neuron count tried during the topology search, with the score it reached and how many trials had passed without improvement.
- [ExhaustiveSearchInstanceTrialInstanceVariable](ExhaustiveSearchInstanceTrialInstanceVariable.md): The variables one candidate topology was given, in sequence, with Removed marking those the search dropped.
- [ExhaustiveSearchInstanceVariable](ExhaustiveSearchInstanceVariable.md): One input variable of an Exhaustive model, with the population statistics, correlation and binning calculated for it during training, how it is normalised, and, where it is a one hot indicator, which categorical field and level it stands for.
- [ExhaustiveSearchInstanceVariableAnomaly](ExhaustiveSearchInstanceVariableAnomaly.md): The population statistics of one variable restricted to the anomalous rows, for comparison against the whole population.
- [ExhaustiveSearchInstanceVariableClassification](ExhaustiveSearchInstanceVariableClassification.md): The population statistics of one variable restricted to the classified rows, for comparison against the whole population.
- [ExhaustiveSearchInstanceVariableHistogram](ExhaustiveSearchInstanceVariableHistogram.md): The binned distribution of one variable over the whole training population.
- [ExhaustiveSearchInstanceVariableHistogramAnomaly](ExhaustiveSearchInstanceVariableHistogramAnomaly.md): The binned distribution of one variable over the anomalous rows.
- [ExhaustiveSearchInstanceVariableHistogramClass](ExhaustiveSearchInstanceVariableHistogramClass.md): The binned distribution of one variable within one class label, which is what a class separation plot is drawn from.
- [ExhaustiveSearchInstanceVariableHistogramClassification](ExhaustiveSearchInstanceVariableHistogramClassification.md): The binned distribution of one variable over the classified rows.
- [ExhaustiveSearchInstanceVariableMultiCollinearity](ExhaustiveSearchInstanceVariableMultiCollinearity.md): The correlation between one pair of Exhaustive variables, which is what the multicollinearity stage uses to drop redundant inputs.
- [ExhaustiveSearchInstanceVersion](ExhaustiveSearchInstanceVersion.md): Audit history for ExhaustiveSearchInstance.

## Exhaustive joins

Every declared, mapped or by name join that has a table of the Exhaustive area at either end, child table first:

```text
"ExhaustiveInstanceCsv"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveInstanceCsv"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceCsv" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceCsvRow"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to one, "ExhaustiveInstanceCsvRow" not readable by dynamic SQL, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveInstanceDatasetUpload"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceDatasetUploadFile"."ExhaustiveInstanceDatasetUploadId" = "ExhaustiveInstanceDatasetUpload"."Id" (declared, one to one, "ExhaustiveInstanceDatasetUploadFile" not readable by dynamic SQL, "ExhaustiveInstanceDatasetUpload" not readable by dynamic SQL)
"ExhaustiveInstanceJson"."ImportId" = "Import"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveInstanceJson"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "ExhaustiveInstanceJson" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ExhaustiveInstanceJsonRow"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to one, "ExhaustiveInstanceJsonRow" not readable by dynamic SQL, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstance"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (declared, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (declared, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceCategoricalField"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceCategoricalField"."ImportId" = "Import"."Id" (by name, many to zero or one)
"ExhaustiveSearchInstanceData"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceData"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePrescriptionHistogram"."ExhaustiveSearchInstancePromotedTrialInstanceVariableId" = "ExhaustiveSearchInstancePromotedTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstance"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstancePromotedTrialInstancePredictedActualId" = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceRoc"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceVariableId" = "ExhaustiveSearchInstanceTrialInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstancePromotedTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstance"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstance"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to one)
"ExhaustiveSearchInstanceTrialInstanceSensitivity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceTopologyTrial"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceTrialInstanceId" = "ExhaustiveSearchInstanceTrialInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (by name, many to zero or one)
"ExhaustiveSearchInstanceTrialInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."CategoricalFieldId" = "ExhaustiveSearchInstanceCategoricalField"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariable"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableAnomaly"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableClassification"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogram"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogram"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ExhaustiveSearchInstanceVariableAnomalyId" = "ExhaustiveSearchInstanceVariableAnomaly"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramAnomaly"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClass"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClass"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClassification"."ExhaustiveSearchInstanceVariableClassificationId" = "ExhaustiveSearchInstanceVariableClassification"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableHistogramClassification"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."TestExhaustiveSearchInstanceVariableId" = "ExhaustiveSearchInstanceVariable"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVariableMultiCollinearity"."ImportId" = "Import"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceCsvId" = "ExhaustiveInstanceCsv"."Id" (by name, many to zero or one, "ExhaustiveInstanceCsv" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveInstanceJsonId" = "ExhaustiveInstanceJson"."Id" (by name, many to zero or one, "ExhaustiveInstanceJson" not readable by dynamic SQL)
"ExhaustiveSearchInstanceVersion"."ExhaustiveSearchInstanceId" = "ExhaustiveSearchInstance"."Id" (declared, many to zero or one)
```

The diagram of the Exhaustive area shows its 30 tables, the 35 joins between them and the 29 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    EntityAnalysisModel
    ExhaustiveInstanceCsv["ExhaustiveInstanceCsv (not readable by dynamic SQL)"]
    ExhaustiveInstanceCsvRow["ExhaustiveInstanceCsvRow (not readable by dynamic SQL)"]
    ExhaustiveInstanceDatasetUpload["ExhaustiveInstanceDatasetUpload (not readable by dynamic SQL)"]
    ExhaustiveInstanceDatasetUploadFile["ExhaustiveInstanceDatasetUploadFile (not readable by dynamic SQL)"]
    ExhaustiveInstanceJson["ExhaustiveInstanceJson (not readable by dynamic SQL)"]
    ExhaustiveInstanceJsonRow["ExhaustiveInstanceJsonRow (not readable by dynamic SQL)"]
    ExhaustiveSearchInstance
    ExhaustiveSearchInstanceCategoricalField
    ExhaustiveSearchInstanceData
    ExhaustiveSearchInstancePrescriptionHistogram
    ExhaustiveSearchInstancePromotedTrialInstance
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a["ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"]
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual
    ExhaustiveSearchInstancePromotedTrialInstanceRoc
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity
    ExhaustiveSearchInstancePromotedTrialInstanceVariable
    ExhaustiveSearchInstanceTrialInstance
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial
    ExhaustiveSearchInstanceTrialInstanceSensitivity
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial
    ExhaustiveSearchInstanceTrialInstanceVariable
    ExhaustiveSearchInstanceVariable
    ExhaustiveSearchInstanceVariableAnomaly
    ExhaustiveSearchInstanceVariableClassification
    ExhaustiveSearchInstanceVariableHistogram
    ExhaustiveSearchInstanceVariableHistogramAnomaly
    ExhaustiveSearchInstanceVariableHistogramClass
    ExhaustiveSearchInstanceVariableHistogramClassification
    ExhaustiveSearchInstanceVariableMultiCollinearity
    ExhaustiveSearchInstanceVersion
    Import
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    ExhaustiveInstanceCsv }o..o| Import : "by name, not readable by dynamic SQL"
    ExhaustiveInstanceCsv }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceCsvRow }o--|| ExhaustiveInstanceCsv : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceDatasetUpload }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceDatasetUploadFile |o--|| ExhaustiveInstanceDatasetUpload : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceJson }o..o| Import : "by name, not readable by dynamic SQL"
    ExhaustiveInstanceJson }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    ExhaustiveInstanceJsonRow }o--|| ExhaustiveInstanceJson : "declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| EntityAnalysisModel : "declared"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceCsv : "declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| ExhaustiveInstanceJson : "declared, not readable by dynamic SQL"
    ExhaustiveSearchInstance }o--o| Import : "declared"
    ExhaustiveSearchInstanceCategoricalField }o--o| ExhaustiveSearchInstance : "declared"
    ExhaustiveSearchInstanceCategoricalField }o..o| Import : "by name"
    ExhaustiveSearchInstanceData }o--o| ExhaustiveSearchInstance : "declared"
    ExhaustiveSearchInstanceData }o--o| Import : "declared"
    ExhaustiveSearchInstancePrescriptionHistogram }o--o| ExhaustiveSearchInstancePromotedTrialInstanceVariable : "declared"
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstancePromotedTrialInstance }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstancePromotedTrialInstancePredictedActual : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstancePromotedTrialInstancePredictedActual }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceRoc }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceSensitivity }o--o| Import : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstanceVariable : "declared"
    ExhaustiveSearchInstancePromotedTrialInstanceVariable }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstance }o--o| ExhaustiveSearchInstance : "declared"
    ExhaustiveSearchInstanceTrialInstance }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o..|| ExhaustiveSearchInstanceVariable : "by name"
    ExhaustiveSearchInstanceTrialInstanceSensitivity }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstanceTrialInstanceTopologyTrial }o--o| Import : "declared"
    ExhaustiveSearchInstanceTrialInstanceVariable }o--o| ExhaustiveSearchInstanceTrialInstance : "declared"
    ExhaustiveSearchInstanceTrialInstanceVariable }o..o| ExhaustiveSearchInstanceVariable : "by name"
    ExhaustiveSearchInstanceTrialInstanceVariable }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstance : "declared"
    ExhaustiveSearchInstanceVariable }o--o| ExhaustiveSearchInstanceCategoricalField : "declared"
    ExhaustiveSearchInstanceVariable }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableAnomaly }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableAnomaly }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableClassification }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableClassification }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableHistogram }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableHistogram }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableHistogramAnomaly }o--o| ExhaustiveSearchInstanceVariableAnomaly : "declared"
    ExhaustiveSearchInstanceVariableHistogramAnomaly }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableHistogramClass }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableHistogramClass }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableHistogramClassification }o--o| ExhaustiveSearchInstanceVariableClassification : "declared"
    ExhaustiveSearchInstanceVariableHistogramClassification }o--o| Import : "declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| ExhaustiveSearchInstanceVariable : "declared"
    ExhaustiveSearchInstanceVariableMultiCollinearity }o--o| Import : "declared"
    ExhaustiveSearchInstanceVersion }o--o| EntityAnalysisModel : "declared"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceCsv : "by name, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o..o| ExhaustiveInstanceJson : "by name, not readable by dynamic SQL"
    ExhaustiveSearchInstanceVersion }o--o| ExhaustiveSearchInstance : "declared"
```

Entity names in the diagram are plain identifiers, so these entities stand for tables whose names are not:

```text
ExhaustiveSearchInstancePromotedTrialInstancePredic_f10ba60a = "ExhaustiveSearchInstancePromotedTrialInstancePredictedActualVar"
```

Every other entity is named exactly as its table.

Not readable by dynamic SQL: "ExhaustiveInstanceCsv", "ExhaustiveInstanceCsvRow", "ExhaustiveInstanceDatasetUpload", "ExhaustiveInstanceDatasetUploadFile", "ExhaustiveInstanceJson", "ExhaustiveInstanceJsonRow", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
