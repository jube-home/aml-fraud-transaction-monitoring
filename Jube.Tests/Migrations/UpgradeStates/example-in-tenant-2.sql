-- State: the example model lives in the client's tenant. On the client-shaped dump the example model moves to tenant 2
-- (ZzClient Bank), so the seeds resolve their tenant to a tenant that also holds the client's own configuration.
UPDATE "EntityAnalysisModel"
SET "TenantRegistryId" = (SELECT "Id" FROM "TenantRegistry" WHERE "Name" = 'ZzClient Bank' ORDER BY "Id" LIMIT 1)
WHERE "Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc';

UPDATE "EntityApproval"
SET "TenantRegistryId" = (SELECT "Id" FROM "TenantRegistry" WHERE "Name" = 'ZzClient Bank' ORDER BY "Id" LIMIT 1)
WHERE "EntityApprovalKindId" = 1
  AND "EntityId" = (SELECT "Id" FROM "EntityAnalysisModel" WHERE "Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc');
