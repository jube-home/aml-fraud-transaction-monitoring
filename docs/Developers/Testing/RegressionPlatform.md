---
layout: default
title: Regression of the platform, authentication, configuration and migrations
nav_order: 44
parent: Testing
grand_parent: Developers
---

# Regression of the platform, authentication, configuration and migrations

Tests that pin the behaviour of API keys, sign-in and sessions, the HTTP middleware pipeline, the dynamic environment
settings, the migrations and the upgrade of a database written by the established release, maker-checker approvals and
the preservation package format against the established behaviour.

## ApiTokensCache

### ApiKeyDisplayAndUniquenessAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiKeyDisplayAndUniquenessAuditTests` — 2 tests. Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                           |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `TheParsedDisplayEndsWithAnEllipsisWhileTheGeneratedDisplayIsTheBareEightCharacters` | Fact | The parsed display ends with an ellipsis while the generated display is the bare eight characters. |
| `ThousandKeysForTheSameUserAreDistinctAndEveryOneParses`                             | Fact | Thousand keys for the same user are distinct and every one parses.                                 |

### ApiKeyHelperAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiKeyHelperAuditTests` — 5 tests. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                             |
|--------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------|
| `AGeneratedKeyParsesBackToTheSameUserKeyAndHash`                         | Fact   | A generated key parses back to the same user key and hash.                           |
| `AGeneratedKeyCarriesALowerCaseSha256HashDisplayPrefixAndBase62Alphabet` | Fact   | A generated key carries a lower case sha256 hash display prefix and base62 alphabet. |
| `UserNamesWithEscapedCharactersSurviveTheRoundTripExactly`               | Theory | User names with escaped characters survive the round trip exactly.                   |
| `AKeyParsedWithADifferentSecretIsRejectedWithNoComponents`               | Fact   | A key parsed with a different secret is rejected with no components.                 |
| `MalformedKeysAreRejectedWithoutThrowing`                                | Theory | Malformed keys are rejected without throwing.                                        |

### ApiKeyHelperHandBuiltKeyAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiKeyHelperHandBuiltKeyAuditTests` — 5 tests. Category: Unit.

| Test                                                   | Kind | Verifies                                                         |
|--------------------------------------------------------|------|------------------------------------------------------------------|
| `AHandBuiltKeyWithVersionOneAndACorrectChecksumParses` | Fact | A hand built key with version one and a correct checksum parses. |
| `AKeyWithThreeSegmentsIsRejected`                      | Fact | A key with three segments is rejected.                           |
| `AKeyWithFiveSegmentsIsRejected`                       | Fact | A key with five segments is rejected.                            |
| `AKeyWithVersionTwoIsRejectedEvenWithAValidChecksum`   | Fact | A key with version two is rejected even with a valid checksum.   |
| `AKeyWhoseLastChecksumCharacterIsChangedIsRejected`    | Fact | A key whose last checksum character is changed is rejected.      |

### ApiTokensCacheAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiTokensCacheAuditTests` — 3 tests. Category: Unit.

| Test                                                                      | Kind | Verifies                                                                                 |
|---------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `AWellFormedKeyWhoseHashWasNeverAddedIsNotFound`                          | Fact | A well formed key whose hash was never added is not found.                               |
| `AMalformedKeyAndAKeyUnderAnotherSecretBothFailAsAParseError`             | Fact | A malformed key and a key under another secret both fail as a parse error.               |
| `TheSetAndRemoveEventsAddAndRemoveAKeyAndRemovingAnUnknownHashIsHarmless` | Fact | The set and remove events add and remove a key and removing an unknown hash is harmless. |

### ApiTokensCacheInputAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiTokensCacheInputAuditTests` — 1 test. Category: Unit.

| Test                                                                | Kind   | Verifies                                                                           |
|---------------------------------------------------------------------|--------|------------------------------------------------------------------------------------|
| `AnUnparseableKeyIsAParseErrorAndNeverANullReferenceOrAKeyNotFound` | Theory | An unparseable key is a parse error and never a null reference or a key not found. |

### ApiTokensCacheRefreshAuditTests

`Jube.Test.Audit.Platform.ApiTokensCache.ApiTokensCacheRefreshAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                                      | Kind | Verifies                                                                                              |
|-------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `AKeyInTheDatabaseValidatesAfterARefreshAndNotAfterItIsSoftDeletedAndRefreshedAgainAsync` | Fact | A key in the database validates after a refresh and not after it is soft deleted and refreshed again. |
| `StartAsyncLoadsTheKeysOnItsFirstPassAndStopsWhenCancelledAsync`                          | Fact | Start async loads the keys on its first pass and stops when cancelled.                                |

## Code

### AbsoluteSessionLifetimeAuditTests

`Jube.Test.Audit.Platform.Code.AbsoluteSessionLifetimeAuditTests` — 4 tests. Category: Unit.

| Test                                               | Kind   | Verifies                                                   |
|----------------------------------------------------|--------|------------------------------------------------------------|
| `TheLifetimeIsReadFromTheIntervalAndValueSettings` | Theory | The lifetime is read from the interval and value settings. |
| `ASessionIsExpiredOnlyStrictlyAfterItsLifetime`    | Fact   | A session is expired only strictly after its lifetime.     |
| `AnUnparsableSessionStartNeverExpires`             | Fact   | An unparsable session start never expires.                 |
| `ADisabledLifetimeNeverExpiresASession`            | Fact   | A disabled lifetime never expires a session.               |

### AntiforgeryEndpointExtensionsAuditTests

`Jube.Test.Audit.Platform.Code.AntiforgeryEndpointExtensionsAuditTests` — 3 tests. Category: Unit.

| Test                                                                             | Kind | Verifies                                                                                  |
|----------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `ACookieOnlySessionWithNoAntiforgeryHeaderIsRefusedAndTheHandlerDoesNotRunAsync` | Fact | A cookie only session with no antiforgery header is refused and the handler does not run. |
| `ACookieOnlySessionWithAGarbageAntiforgeryHeaderIsRefusedAsInvalidAsync`         | Fact | A cookie only session with a garbage antiforgery header is refused as invalid.            |
| `ARequestWithABearerTokenAnApiKeyOrNoCredentialsIsNotBoundByTheFilterAsync`      | Fact | A request with a bearer token an api key or no credentials is not bound by the filter.    |

### AuthenticationCookieIssuerAuditTests

`Jube.Test.Audit.Platform.Code.AuthenticationCookieIssuerAuditTests` — 6 tests. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                           |
|-------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `TheDefaultSettingsIssueAnHttpOnlyLaxSessionCookieWithNoSecureFlag`                 | Fact | The default settings issue an http only lax session cookie with no secure flag.                    |
| `SecureHttpCookieAddsTheSecureFlagAndStrictSameSite`                                | Fact | Secure http cookie adds the secure flag and strict same site.                                      |
| `StrictCookieSetToFalseDowngradesASecureCookieToLax`                                | Fact | Strict cookie set to false downgrades a secure cookie to lax.                                      |
| `ASessionCookieCarriesNoExpiryAndAPersistentCookieDoes`                             | Fact | A session cookie carries no expiry and a persistent cookie does.                                   |
| `IssuingTheCookiePublishesTheSessionExpiryHeaderInRoundTripFormat`                  | Fact | Issuing the cookie publishes the session expiry header in round trip format.                       |
| `DeletingTheCookieExpiresItInThePastWithTheSameAttributesAndRemovesTheExpiryHeader` | Fact | Deleting the cookie expires it in the past with the same attributes and removes the expiry header. |

### AuthenticationSchemeHandlerAuditTests

`Jube.Test.Audit.Platform.Code.AuthenticationSchemeHandlerAuditTests` — 2 tests. Category: Unit.

| Test                                                                     | Kind | Verifies                                                                      |
|--------------------------------------------------------------------------|------|-------------------------------------------------------------------------------|
| `AuthenticateYieldsNoResultAndWritesNothingAsync`                        | Fact | Authenticate yields no result and writes nothing.                             |
| `ChallengeSetsUnauthorisedAndForbidSetsForbiddenWithNoHeaderOrBodyAsync` | Fact | Challenge sets unauthorised and forbid sets forbidden with no header or body. |

### CookieSessionRequestAuditTests

`Jube.Test.Audit.Platform.Code.CookieSessionRequestAuditTests` — 1 test. Category: Unit.

| Test                                                           | Kind   | Verifies                                                                   |
|----------------------------------------------------------------|--------|----------------------------------------------------------------------------|
| `OnlyACookieWithNoAuthorisationOrApiKeyHeaderIsACookieSession` | Theory | Only a cookie with no authorisation or api key header is a cookie session. |

### CookieSessionRequestConstantsAuditTests

`Jube.Test.Audit.Platform.Code.CookieSessionRequestConstantsAuditTests` — 1 test. Category: Unit.

| Test                                                | Kind | Verifies                                                   |
|-----------------------------------------------------|------|------------------------------------------------------------|
| `TheCookieAndAntiforgeryHeaderNamesAreMastersNames` | Fact | The cookie and antiforgery header names are masters names. |

### JwtAuditTests

`Jube.Test.Audit.Platform.Code.JwtAuditTests` — 3 tests. Category: Unit.

| Test                                                                    | Kind | Verifies                                                                            |
|-------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------|
| `ATokenCarriesTheUserSessionStartIssuerAudienceAndAFifteenMinuteExpiry` | Fact | A token carries the user session start issuer audience and a fifteen minute expiry. |
| `AnExplicitExpiryReplacesTheFifteenMinuteDefault`                       | Fact | An explicit expiry replaces the fifteen minute default.                             |
| `TheSessionStartDefaultsToTheIssueTimeWhenNoneIsGiven`                  | Fact | The session start defaults to the issue time when none is given.                    |

### JwtDefaultsAuditTests

`Jube.Test.Audit.Platform.Code.JwtDefaultsAuditTests` — 3 tests. Category: Unit.

| Test                                                                          | Kind | Verifies                                                                                    |
|-------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `WithNoTimesGivenTheTokenLivesFifteenMinutesFromNowAndRecordsTheSessionStart` | Fact | With no times given the token lives fifteen minutes from now and records the session start. |
| `AnExplicitExpiryIsHonouredAndNotReplacedByTheFifteenMinuteDefault`           | Fact | An explicit expiry is honoured and not replaced by the fifteen minute default.              |
| `TheIssuedMillisecondsClaimIsNamedAsMasterTokensExpect`                       | Fact | The issued milliseconds claim is named as master tokens expect.                             |

### PermissionValidationAuditTests

`Jube.Test.Audit.Platform.Code.PermissionValidationAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                               | Kind | Verifies                                                               |
|--------------------------------------------------------------------|------|------------------------------------------------------------------------|
| `ValidateIsAnyOfAndAnEmptyRequestMatchesNothingAsync`              | Fact | Validate is any of and an empty request matches nothing.               |
| `ALandlordPassesEveryRequestThatNamesAtLeastOneSpecificationAsync` | Fact | A landlord passes every request that names at least one specification. |

### SessionExpiryAuditTests

`Jube.Test.Audit.Platform.Code.SessionExpiryAuditTests` — 5 tests. Category: Unit.

| Test                                             | Kind | Verifies                                                |
|--------------------------------------------------|------|---------------------------------------------------------|
| `PublishWritesTheRoundTripHeaderInUtc`           | Fact | Publish writes the round trip header in utc.            |
| `ResolveReadsTheExpClaimWhenNothingWasPublished` | Fact | Resolve reads the exp claim when nothing was published. |
| `RevokeClearsThePublishedValueAndTheHeader`      | Fact | Revoke clears the published value and the header.       |
| `ThePublishedValueWinsOverTheExpClaim`           | Fact | The published value wins over the exp claim.            |
| `AContextWithNeitherResolvesToNull`              | Fact | A context with neither resolves to null.                |

## Convention

### AntiforgeryFilterMasterRoutesConventionTests

`Jube.Test.Audit.Platform.Convention.AntiforgeryFilterMasterRoutesConventionTests` — 1 test. Category: Unit.

| Test                                                                                | Kind | Verifies                                                                                          |
|-------------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------------|
| `EveryEndpointFileThatCarriedTheAntiforgeryFilterOnMasterStillCarriesAtLeastAsMany` | Fact | Every endpoint file that carried the antiforgery filter on master still carries at least as many. |

### MasterRouteInventoryParityTests

`Jube.Test.Audit.Platform.Convention.MasterRouteInventoryParityTests` — 1 test. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                     |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------|
| `EveryRouteMasterMappedIsStillMappedByAnEndpointFileExceptTheNamedRetiredOnes` | Fact | Every route master mapped is still mapped by an endpoint file except the named retired ones. |

## DynamicEnvironment

### ApplyAtomicityAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.ApplyAtomicityAuditTests` — 4 tests. Category: Unit. Collection:
AuditEnvironmentVariables.

| Test                                                                  | Kind   | Verifies                                                                          |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------|
| `ACandidateWithOneInvalidValueIsRejectedWholeAndTheRunningValuesStay` | Fact   | A candidate with one invalid value is rejected whole and the running values stay. |
| `AValidCandidateIsAppliedAndWithdrawingTheOverrideRestoresTheDefault` | Fact   | A valid candidate is applied and withdrawing the override restores the default.   |
| `AnEmptyValueForARequiredKeyCannotWeakenTheRunningValue`              | Theory | An empty value for a required key cannot weaken the running value.                |
| `AChangedHandlerThatThrowsDoesNotStopApplyAndTheErrorIsLogged`        | Fact   | A changed handler that throws does not stop apply and the error is logged.        |

### ApplyConcurrencyAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.ApplyConcurrencyAuditTests` — 1 test. Category: Unit. Collection:
AuditEnvironmentVariables.

| Test                                                                           | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `ReadersNeverSeeNullOrAMixedPairWhileAWriterAppliesAndWithdrawsOverridesAsync` | Fact | Readers never see null or a mixed pair while a writer applies and withdraws overrides. |

### EnvironmentSettingRestartAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.EnvironmentSettingRestartAuditTests` — 1 test. Category: Service.
Collection: PlatformHoldGate.

| Test                                                                           | Kind | Verifies                                                                               |
|--------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------|
| `AStoredOverrideIsAppliedByANewEnvironmentAfterARestartAndWithdrawnAgainAsync` | Fact | A stored override is applied by a new environment after a restart and withdrawn again. |

### MasterEnvironmentStillStartsAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.MasterEnvironmentStillStartsAuditTests` — 3 tests. Category: Unit.
Collection: AuditEnvironmentVariables.

| Test                                                                                | Kind | Verifies                                                                                           |
|-------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `AnEnvironmentThatSetsNoneOfTheNewKeysConstructsWithEveryDefault`                   | Fact | An environment that sets none of the new keys constructs with every default.                       |
| `AnUnsupportedSerialisationModeIsRefusedNamingTheKey`                               | Fact | An unsupported serialisation mode is refused naming the key.                                       |
| `EveryMasterKeySetToItsMasterDefaultStillConstructsAndTheRemovedKeyIsNotRegistered` | Fact | Every master key set to its master default still constructs and the removed key is not registered. |

### MasterRedisSettingNamesAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.MasterRedisSettingNamesAuditTests` — 3 tests. Category: Unit.

| Test                                                          | Kind   | Verifies                                                               |
|---------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `TheRespNamedSettingKeepsTheDefaultOfTheMasterRedisName`      | Theory | The resp named setting keeps the default of the master redis name.     |
| `AMasterRedisNamedOverrideStillConfiguresTheRespNamedSetting` | Theory | A master redis named override still configures the resp named setting. |
| `TheAliasTableHoldsExactlyTheFourteenMasterNames`             | Fact   | The alias table holds exactly the fourteen master names.               |

### MasterSettingDefaultsParityTests

`Jube.Test.Audit.Platform.DynamicEnvironment.MasterSettingDefaultsParityTests` — 3 tests. Category: Unit.

| Test                                                              | Kind | Verifies                                                                   |
|-------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `EveryMasterSettingKeepsItsMasterDefaultExceptTheDeclaredChanges` | Fact | Every master setting keeps its master default except the declared changes. |
| `TheMasterDefaultsTableHoldsAllThreeHundredAndFourMasterKeys`     | Fact | The master defaults table holds all three hundred and four master keys.    |
| `EveryDeclaredChangeIsRecordedAsADifferentValueFromMaster`        | Fact | Every declared change is recorded as a different value from master.        |

### RequiredSettingsAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.RequiredSettingsAuditTests` — 1 test. Category: Unit. Collection:
EnvironmentVariableCollection.

| Test                                                                             | Kind   | Verifies                                                                                     |
|----------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `ARequiredSettingMissingFromTheEnvironmentStopsConstructionWithAMessageNamingIt` | Theory | A required setting missing from the environment stops construction with a message naming it. |

### SecretTokenAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.SecretTokenAuditTests` — 1 test. Category: Unit. Collection:
EnvironmentVariableCollection.

| Test                                                                                | Kind | Verifies                                                                                             |
|-------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `ATokenIsReplacedByTheTrimmedFileContentAndMissingOrEmptyFilesLeaveTheTokenInPlace` | Fact | A token is replaced by the trimmed file content and missing or empty files leave the token in place. |

### SecurityDefaultsAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.SecurityDefaultsAuditTests` — 1 test. Category: Unit.

| Test                                                          | Kind   | Verifies                                                             |
|---------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `TheSecurityAndAuthenticationSettingsKeepTheirMasterDefaults` | Theory | The security and authentication settings keep their master defaults. |

### SettingPrecedenceAuditTests

`Jube.Test.Audit.Platform.DynamicEnvironment.SettingPrecedenceAuditTests` — 4 tests. Category: Unit.

| Test                                             | Kind | Verifies                                                |
|--------------------------------------------------|------|---------------------------------------------------------|
| `AnUnknownKeyReadsAsNull`                        | Fact | An unknown key reads as null.                           |
| `AKnownKeyWithNoOverrideReadsItsDefault`         | Fact | A known key with no override reads its default.         |
| `AnEnvironmentOverrideReplacesTheDefault`        | Fact | An environment override replaces the default.           |
| `AnEmptyEnvironmentVariableDoesNotBlankADefault` | Fact | An empty environment variable does not blank a default. |

## Endpoints

### AuthenticationEndpointsAuditTests

`Jube.Test.Audit.Platform.Endpoints.AuthenticationEndpointsAuditTests` — 3 tests. Category: Service. Collection:
Database.

| Test                                          | Kind   | Verifies                                      |
|-----------------------------------------------|--------|-----------------------------------------------|
| `TheSignInRoutesAreReachableAnonymouslyAsync` | Theory | The sign in routes are reachable anonymously. |
| `ChangePasswordRequiresASessionAsync`         | Fact   | Change password requires a session.           |
| `ABodyOver32KibIsRefusedWith413Async`         | Fact   | A body over32 kib is refused with413.         |

### ChangePasswordCrossSiteAuditTests

`Jube.Test.Audit.Platform.Endpoints.ChangePasswordCrossSiteAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                                      | Kind | Verifies                                                                                            |
|-------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `ACookieSessionPostWithNoOriginEvidenceOrAForeignOriginIsForbiddenAndChangesNothingAsync` | Fact | A cookie session post with no origin evidence or a foreign origin is forbidden and changes nothing. |

### LogoutAuditTests

`Jube.Test.Audit.Platform.Endpoints.LogoutAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                              | Kind | Verifies                                                            |
|-------------------------------------------------------------------|------|---------------------------------------------------------------------|
| `AnAnonymousLogoutSucceedsAndExpiresTheAuthenticationCookieAsync` | Fact | An anonymous logout succeeds and expires the authentication cookie. |

### OAuthEntryPointAuditTests

`Jube.Test.Audit.Platform.Endpoints.OAuthEntryPointAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                        | Kind   | Verifies                                                          |
|-------------------------------------------------------------|--------|-------------------------------------------------------------------|
| `WithOAuthOffTheEntryPointIsNotFoundAndNeverRedirectsAsync` | Theory | With o auth off the entry point is not found and never redirects. |

## EntityApproval

### ApprovalRequirementSettingsAuditTests

`Jube.Test.Audit.Platform.EntityApproval.ApprovalRequirementSettingsAuditTests` — 2 tests. Category: Unit.

| Test                                                        | Kind   | Verifies                                                               |
|-------------------------------------------------------------|--------|------------------------------------------------------------------------|
| `EveryKindHasARegisteredSettingNamedAfterIt`                | Theory | Every kind has a registered setting named after it.                    |
| `TheFirstFourteenKindsKeepTheirMasterIdsAndAllIdsAreUnique` | Fact   | The first fourteen kinds keep their master ids and all ids are unique. |

### ApprovalRequirementsAuditTests

`Jube.Test.Audit.Platform.EntityApproval.ApprovalRequirementsAuditTests` — 4 tests. Category: Unit.

| Test                                                     | Kind   | Verifies                                                           |
|----------------------------------------------------------|--------|--------------------------------------------------------------------|
| `TheGlobalSettingAppliesToEveryKindAndDefaultsToOne`     | Theory | The global setting applies to every kind and defaults to one.      |
| `APerKindSettingOverridesTheGlobalOneForThatKindOnly`    | Fact   | A per kind setting overrides the global one for that kind only.    |
| `AModelRequirementIsAppliedOnlyWhenWellFormedAndInRange` | Theory | A model requirement is applied only when well formed and in range. |
| `FormatWritesTheKindIdsInOrderAndAnEmptyMapAsNull`       | Fact   | Format writes the kind ids in order and an empty map as null.      |

### ApprovalsRequiredMasterParityTests

`Jube.Test.Audit.Platform.EntityApproval.ApprovalsRequiredMasterParityTests` — 5 tests. Category: Unit.

| Test                                                                          | Kind   | Verifies                                                                                     |
|-------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------|
| `TheRequirementTheUpgradeRecordsOnExistingApprovalsIsTheOneMasterResolved`    | Theory | The requirement the upgrade records on existing approvals is the one master resolved.        |
| `TheSettingResolvesAsItDidOnMasterForInputsWhereTheyAgree`                    | Theory | The setting resolves as it did on master for inputs where they agree.                        |
| `ZeroNowSwitchesApprovalOffWhereMasterRequiredOne`                            | Fact   | Zero now switches approval off where master required one.                                    |
| `ValuesMasterAcceptedAboveTenOrWithWhitespaceOrASignResolveAsTheyDidOnMaster` | Theory | Values master accepted above ten or with whitespace or a sign resolve as they did on master. |
| `AZeroWrittenAnyOtherWayThanExactlyZeroStillNeedsOneApprovalAsOnMaster`       | Theory | A zero written any other way than exactly zero still needs one approval, as on master.       |

### EntityApprovalConcurrentDecisionAuditTests

`Jube.Test.Audit.Platform.EntityApproval.EntityApprovalConcurrentDecisionAuditTests` — 1 test. Category: Service.
Collection: Database.

| Test                                                                                      | Kind | Verifies                                                                                              |
|-------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------|
| `TwoApprovalsOfTheSameVersionByTheSameCheckerLeaveExactlyOneRowAndTheLoserIsRefusedAsync` | Fact | Two approvals of the same version by the same checker leave exactly one row and the loser is refused. |

### EntityApprovalDecisionMatrixAuditTests

`Jube.Test.Audit.Platform.EntityApproval.EntityApprovalDecisionMatrixAuditTests` — 7 tests. Category: Service.
Collection: Database.

| Test                                                                                       | Kind | Verifies                                                                                             |
|--------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `TheMakerIsRecognisedWhateverTheCaseOfTheirNameAsync`                                      | Fact | The maker is recognised whatever the case of their name.                                             |
| `ASecondCheckerCannotApproveOrRejectAVersionAlreadyInEffectAsync`                          | Fact | A second checker cannot approve or reject a version already in effect.                               |
| `ARejectedVersionCannotBeRejectedAgainAndNoSecondRowIsWrittenAsync`                        | Fact | A rejected version cannot be rejected again and no second row is written.                            |
| `ACheckerOfAnotherTenantFindsNothingAndWritesNothingAsync`                                 | Fact | A checker of another tenant finds nothing and writes nothing.                                        |
| `AUserWithoutThePermissionWritesNothingAsync`                                              | Fact | A user without the permission writes nothing.                                                        |
| `WithTwoApprovalsRequiredOneApprovalLeavesItPendingAndTheSameCheckerIsRefusedASecondAsync` | Fact | With two approvals required one approval leaves it pending and the same checker is refused a second. |
| `ANoteOfExactlyTheLimitIsStoredInFullAsync`                                                | Fact | A note of exactly the limit is stored in full.                                                       |

### EntityApprovalResolverExhaustiveParityTests

`Jube.Test.Audit.Platform.EntityApproval.EntityApprovalResolverExhaustiveParityTests` — 1 test. Category: Unit.

| Test                                                                                         | Kind | Verifies                                                                                                    |
|----------------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------|
| `EveryCombinationOfThreeVersionsResolvesAsTheMasterResolverDidForOneAndTwoApprovalsRequired` | Fact | Every combination of three versions resolves as the master resolver did for one and two approvals required. |

### EntityApprovalResolverMasterParityTests

`Jube.Test.Audit.Platform.EntityApproval.EntityApprovalResolverMasterParityTests` — 2 tests. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                 |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `RowsWrittenByMasterResolveAsTheMasterResolverDidWithOneApprovalRequired`   | Theory | Rows written by master resolve as the master resolver did with one approval required.    |
| `RowsCarryingARequirementOfTwoResolveAsTheMasterResolverDidWithTwoRequired` | Fact   | Rows carrying a requirement of two resolve as the master resolver did with two required. |

## Middlewares

### ConditionalConnectionCloseMiddlewareAuditTests

`Jube.Test.Audit.Platform.Middlewares.ConditionalConnectionCloseMiddlewareAuditTests` — 1 test. Category: Unit.

| Test                                                                            | Kind | Verifies                                                                                |
|---------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------|
| `TheNextMiddlewareRunsOnceAndTheCloseHeaderIsAppliedWhenTheResponseStartsAsync` | Fact | The next middleware runs once and the close header is applied when the response starts. |

### EmptyBodyGuardMiddlewareAuditTests

`Jube.Test.Audit.Platform.Middlewares.EmptyBodyGuardMiddlewareAuditTests` — 10 tests. Category: Unit.

| Test                                                                                      | Kind   | Verifies                                                                                            |
|-------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------|
| `AnEmptyJsonBodyOnAWriteMethodIsRefusedAsync`                                             | Theory | An empty json body on a write method is refused.                                                    |
| `AnEmptyChunkedPostIsRefusedAsync`                                                        | Fact   | An empty chunked post is refused.                                                                   |
| `AGetWithNoBodyIsPassedOnAsync`                                                           | Fact   | A get with no body is passed on.                                                                    |
| `ABodyOfExactlyTheInspectionLimitIsPassedOnReadableInFullFromTheStartAsync`               | Fact   | A body of exactly the inspection limit is passed on readable in full from the start.                |
| `ABodyOneByteOverTheLimitIsRefusedByContentLengthWithPayloadTooLargeAsync`                | Fact   | A body one byte over the limit is refused by content length with payload too large.                 |
| `AChunkedBodyOneByteOverTheLimitIsRefusedByTheReadLoopWithPayloadTooLargeAsync`           | Fact   | A chunked body one byte over the limit is refused by the read loop with payload too large.          |
| `EscapedNulAndOverflowingNumbersAreRefusedAndTheControlsArePassedOnAsync`                 | Theory | Escaped nul and overflowing numbers are refused and the controls are passed on.                     |
| `ARawNulByteInTheBodyIsRefusedAsync`                                                      | Fact   | A raw nul byte in the body is refused.                                                              |
| `ADeleteCarryingAnOverflowingNumberIsPassedOnBecauseOnlyPostPutAndPatchAreInspectedAsync` | Fact   | A delete carrying an overflowing number is passed on because only post put and patch are inspected. |
| `AnEndpointThatDoesNotAcceptJsonIsNeverInspectedAsync`                                    | Fact   | An endpoint that does not accept json is never inspected.                                           |

### HybridAuthHandlerApiKeyAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerApiKeyAuditTests` — 6 tests. Category: Unit.

| Test                                                                         | Kind | Verifies                                                                              |
|------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AKnownApiKeyAuthenticatesAsItsUserWithTheApiHmacKeyMethodAsync`             | Fact | A known api key authenticates as its user with the api hmac key method.               |
| `AWellFormedApiKeyUnknownToTheCacheFailsAsNotFoundWithoutAnErrorLogAsync`    | Fact | A well formed api key unknown to the cache fails as not found without an error log.   |
| `AMalformedApiKeyFailsAsTheServiceBeingUnavailableAndIsLoggedAsAnErrorAsync` | Fact | A malformed api key fails as the service being unavailable and is logged as an error. |
| `AKnownApiKeyOfABlockedUserFailsAsNotFoundAsync`                             | Fact | A known api key of a blocked user fails as not found.                                 |
| `AFailedApiKeyIsFinalAndAValidBearerTokenDoesNotRescueTheRequestAsync`       | Fact | A failed api key is final and a valid bearer token does not rescue the request.       |
| `ARequestWithNoCredentialsProducesNoResultAsync`                             | Fact | A request with no credentials produces no result.                                     |

### HybridAuthHandlerApiKeyUserStateAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerApiKeyUserStateAuditTests` — 2 tests. Category: Service.
Collection: Database.

| Test                                                                        | Kind | Verifies                                                                              |
|-----------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `AKeyWorksWhileTheUserIsInGoodStandingAndFailsOnceThePasswordIsLockedAsync` | Fact | A key works while the user is in good standing and fails once the password is locked. |
| `AFreshHandlerWithEmptyCachesStillRefusesALockedUsersKeyAsync`              | Fact | A fresh handler with empty caches still refuses a locked users key.                   |

### HybridAuthHandlerChallengeAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerChallengeAuditTests` — 3 tests. Category: Service. Collection:
Database.

| Test                                                                   | Kind | Verifies                                                                                                                                        |
|------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAnonymousApiRequestIsChallengedWith401AndNeverRedirectedAsync`      | Fact | An anonymous api request is challenged with401 and never redirected.                                                                            |
| `AnApiRefusalOfAPermissionIsAProblemDocumentCarryingItsStatusAsync`    | Fact | An api refusal of a user without the permission is 403 with an application/problem+json document carrying its status.                           |
| `AnApiPathNoEndpointAnswersIsChallengedBeforeItIsReportedMissingAsync` | Fact | An api path no endpoint answers is 401 to an anonymous caller, so which api paths exist is not told before sign-in, and 404 to a signed-in one. |

### HybridAuthHandlerFailClosedAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerFailClosedAuditTests` — 1 test. Category: Unit.

| Test                                                                                     | Kind | Verifies                                                                                             |
|------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `AFailingUserStateLookupFailsTheApiKeyClosedLogsOneErrorAndLeaksNothingToTheClientAsync` | Fact | A failing user state lookup fails the api key closed logs one error and leaks nothing to the client. |

### HybridAuthHandlerFailureModesAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerFailureModesAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                                          | Kind | Verifies                                                                                             |
|-----------------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------------|
| `EveryCredentialFailureModeIsRejectedWith401WithoutIssuingCookiesOrEchoingTheCredentialAsync` | Fact | Every credential failure mode is rejected with401 without issuing cookies or echoing the credential. |

### HybridAuthHandlerJwtAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerJwtAuditTests` — 9 tests. Category: Service. Collection:
Database.

| Test                                                                              | Kind | Verifies                                                                                 |
|-----------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------|
| `ATokenExpiredFiveMinutesAgoFailsAsExpiredAsync`                                  | Fact | A token expired five minutes ago fails as expired.                                       |
| `ATokenExpiredTenSecondsAgoStillAuthenticatesWithinTheThirtySecondClockSkewAsync` | Fact | A token expired ten seconds ago still authenticates within the thirty second clock skew. |
| `ATokenSignedWithAnotherKeyFailsAsInvalidAsync`                                   | Fact | A token signed with another key fails as invalid.                                        |
| `ATokenWithAWrongIssuerFailsAsInvalidWithNoPrincipalAsync`                        | Fact | A token with a wrong issuer fails as invalid with no principal.                          |
| `ATokenWithAWrongAudienceFailsAsInvalidWithNoPrincipalAsync`                      | Fact | A token with a wrong audience fails as invalid with no principal.                        |
| `AnUnsignedTokenWithAlgorithmNoneFailsAsInvalidAsync`                             | Fact | An unsigned token with algorithm none fails as invalid.                                  |
| `ASessionSurvivesARestartBecauseNothingIsHeldInMemoryAsync`                       | Fact | A session survives a restart because nothing is held in memory.                          |
| `AHandlerWithAKeyDifferingInTheLastCharacterRejectsTheSameTokenAsync`             | Fact | A handler with a key differing in the last character rejects the same token.             |
| `ATokenOlderThanTheAbsoluteSessionLifetimeFailsAsExpiredSessionAsync`             | Fact | A token older than the absolute session lifetime fails as expired session.               |

### HybridAuthHandlerPrecedenceAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerPrecedenceAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                      | Kind | Verifies                                                                           |
|---------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `AnApiKeyIsTriedFirstAndItsFailureIsFinalEvenWithAValidBearerTokenAsync`  | Fact | An api key is tried first and its failure is final even with a valid bearer token. |
| `AGarbageBearerTokenBeatsAValidCookieAndTheCookieAloneAuthenticatesAsync` | Fact | A garbage bearer token beats a valid cookie and the cookie alone authenticates.    |

### HybridAuthHandlerRevocationAuditTests

`Jube.Test.Audit.Platform.Middlewares.HybridAuthHandlerRevocationAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                           | Kind | Verifies                                                                              |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------|
| `RevokingAUsersTokensFailsTheirOlderTokenAndLeavesAnotherUsersTokenValidAsync` | Fact | Revoking a users tokens fails their older token and leaves another users token valid. |
| `ALockedOrInactiveOrDeletedUserFailsEvenWithAValidTokenAsync`                  | Fact | A locked or inactive or deleted user fails even with a valid token.                   |

### RequestHardeningMatrixAuditTests

`Jube.Test.Audit.Platform.Middlewares.RequestHardeningMatrixAuditTests` — 1 test. Category: Unit.

| Test                                                                           | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `OnlyACookieOnlyStateChangingRequestWithCrossSiteOrNoEvidenceIsForbiddenAsync` | Theory | Only a cookie only state changing request with cross site or no evidence is forbidden. |

### RequestHardeningMiddlewareAuditTests

`Jube.Test.Audit.Platform.Middlewares.RequestHardeningMiddlewareAuditTests` — 12 tests. Category: Unit.

| Test                                                                               | Kind   | Verifies                                                                                                                                                                                                                                    |
|------------------------------------------------------------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `ANulInThePathOrQueryIsRefusedWithBadRequestBeforeTheNextMiddlewareAsync`          | Theory | A nul in the path or query is refused with bad request before the next middleware.                                                                                                                                                          |
| `ASortFieldOrSortDirectionThatIsNotAPlainNameIsRefusedWithBadRequestAsync` | Theory | A sortField or a sortDirection that is not a plain name, on an API path, is refused with 400 before the next middleware. |
| `ANamedSortAnOmittedSortAndASortOutsideTheApiArePassedOnAsync` | Theory | A named sort, an omitted or empty sort, and a sort on a path outside the API are passed on. |
| `ACookieOnlyPostWithCrossOriginOrNoOriginEvidenceIsForbiddenAsync`                 | Theory | A cookie only post with cross origin or no origin evidence is forbidden.                                                                                                                                                                    |
| `ACookieOnlyPostWithSameOriginEvidenceIsPassedOnAsync`                             | Theory | A cookie only post with same origin evidence is passed on.                                                                                                                                                                                  |
| `TheSameOriginRuleBindsOnlyCookieOnlySessionsAndIsOnUnlessTheSettingIsFalseAsync`  | Fact   | The same origin rule binds only cookie only sessions and is on unless the setting is false.                                                                                                                                                 |
| `ACrossSiteGetToASideEffectingPrefixIsForbiddenForACookieSessionAsync`             | Theory | A cross site get to a side effecting prefix is forbidden for a cookie session.                                                                                                                                                              |
| `AnOrdinaryCrossSiteGetOfACookieSessionIsAllowedAsync`                             | Fact   | An ordinary cross site get of a cookie session is allowed.                                                                                                                                                                                  |
| `ABareNullJsonBodyIsRefusedAndAnObjectHoldingNullIsPassedOnWithTheBodyIntactAsync` | Theory | A bare null json body is refused and an object holding null is passed on with the body intact.                                                                                                                                              |
| `ABareNullJsonBodyToAnExemptPrefixIsPassedOnAsync`                                 | Theory | A bare null json body to an exempt prefix is passed on.                                                                                                                                                                                     |
| `TheNegotiateRoutesAreNotFoundUnlessNegotiateAuthenticationIsOnAsync`              | Theory | The negotiate routes are not found unless negotiate authentication is on.                                                                                                                                                                   |
| `ARewriteHeaderThatRedirectsToAnotherApiAddressIsRefusedWithBadRequestAsync`       | Theory | An X-Original-URL or X-Rewrite-URL header naming an API address other than the path the request was sent to is refused with 400 before the next middleware; one that repeats the request's own path, or names a client route, is passed on. |

### RequestHardeningOriginEdgeAuditTests

`Jube.Test.Audit.Platform.Middlewares.RequestHardeningOriginEdgeAuditTests` — 2 tests. Category: Unit.

| Test                                                                  | Kind   | Verifies                                                                     |
|-----------------------------------------------------------------------|--------|------------------------------------------------------------------------------|
| `TheOriginMustMatchTheRequestAuthorityExactlyAsync`                   | Theory | The origin must match the request authority exactly.                         |
| `WhenSecFetchSiteIsPresentItAloneDecidesEvenWithAMatchingOriginAsync` | Fact   | When sec fetch site is present it alone decides even with a matching origin. |

### RequestHardeningSafeMethodsAuditTests

`Jube.Test.Audit.Platform.Middlewares.RequestHardeningSafeMethodsAuditTests` — 1 test. Category: Unit.

| Test                                                          | Kind   | Verifies                                                           |
|---------------------------------------------------------------|--------|--------------------------------------------------------------------|
| `ACrossSiteCookieOnlyRequestPassesOnlyForTheSafeMethodsAsync` | Theory | A cross site cookie only request passes only for the safe methods. |

### SwaggerGateAuditTests

`Jube.Test.Audit.Platform.Middlewares.SwaggerGateAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                   | Kind   | Verifies                                                |
|--------------------------------------------------------|--------|---------------------------------------------------------|
| `AnAnonymousSwaggerRequestIsNeverAnsweredWith200Async` | Theory | An anonymous swagger request is never answered with200. |

### TokenRefreshMiddlewareAuditTests

`Jube.Test.Audit.Platform.Middlewares.TokenRefreshMiddlewareAuditTests` — 4 tests. Category: Unit.

| Test                                                                                    | Kind | Verifies                                                                                       |
|-----------------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------------------|
| `LogoutPathsAnonymousRequestsApiKeySessionsAndBearerOnlyRequestsAreNeverRefreshedAsync` | Fact | Logout paths anonymous requests api key sessions and bearer only requests are never refreshed. |
| `ACookieSessionIsRefreshedKeepingTheOriginalSessionStartAndAFifteenMinuteExpiryAsync`   | Fact | A cookie session is refreshed keeping the original session start and a fifteen minute expiry.  |
| `ASessionPastItsAbsoluteLifetimeIsNotRefreshedAsync`                                    | Fact | A session past its absolute lifetime is not refreshed.                                         |
| `TheRefreshedExpiryIsCappedAtTheSessionStartPlusTheAbsoluteLifetimeAsync`               | Fact | The refreshed expiry is capped at the session start plus the absolute lifetime.                |

## Migrations

### ApprovalRequirementSqlAuditTests

`Jube.Test.Audit.Platform.Migrations.ApprovalRequirementSqlAuditTests` — 1 test. Category: Unit.

| Test                                                                        | Kind   | Verifies                                                                                 |
|-----------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `TheRequirementIsRecordedOnlyOnApprovedRowsThatHaveNoneAndNothingIsDeleted` | Theory | The requirement is recorded only on approved rows that have none and nothing is deleted. |

### UpgradedClientModelLoadsAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradedClientModelLoadsAuditTests` — 1 test. Category: SeedState. Collection:
AuditUpgradedClient.

| Test                                                                               | Kind | Verifies                                                                                  |
|------------------------------------------------------------------------------------|------|-------------------------------------------------------------------------------------------|
| `TheEngineLoadsEveryRuleListDictionaryCounterAndAdaptationTheClientModelHeldAsync` | Fact | The engine loads every rule list dictionary counter and adaptation the client model held. |

### UpgradedClientCasesAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradedClientCasesAuditTests` — 5 tests. Category: SeedState. Collection:
AuditUpgradedClient.

| Test                                                                                 | Kind | Verifies                                                                                           |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `EveryCaseFileIsReturnedWithTheBytesItHadAsync`                                      | Fact | Every case file is returned with the bytes it had.                                                 |
| `EveryCaseKeepsItsKeyStatusLockDiaryAndClosedStateAsync`                             | Fact | Every case keeps its key status lock diary and closed state.                                       |
| `EveryNoteAndEventTheCaseHeldIsStillReturnedAsync`                                   | Fact | Every note and event the case held is still returned.                                              |
| `TheExtractionListHoldsEveryXPathTheWorkflowHeldAsync`                               | Fact | The extraction list holds every x path the workflow held.                                          |
| `TheJournalOfACaseKeyedOnAFieldThatIsNotAnArchiveKeyReturnsTheRowsOfThePayloadAsync` | Fact | The journal of a case keyed on a field that is not an archive key returns the rows of the payload. |

### UpgradedClientAccessAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradedClientAccessAuditTests` — 5 tests. Category: SeedState. Collection:
AuditUpgradedClient.

| Test                                                                                   | Kind   | Verifies                                                                                           |
|----------------------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------------------|
| `ARoleKeepsEveryPermissionItHeldAsync`                                                 | Theory | A role keeps every permission it held.                                                             |
| `ARoleThatIsNotAnAdministratorEquivalentIsNotWidenedAsync`                             | Theory | A role that is not an administrator equivalent is not widened.                                     |
| `ATokenSignedWithTheClientKeyIsAcceptedForAnActiveUserAndRefusedForAnInactiveOneAsync` | Fact   | A token signed with the client key is accepted for an active user and refused for an inactive one. |
| `AnInactiveOrDeletedUserHasNoAccessAsync`                                              | Theory | An inactive or deleted user has no access.                                                         |
| `TheServiceApiKeyOfVersionOneStillAuthenticatesAsItsUserAsync`                         | Fact   | The service api key of version one still authenticates as its user.                                |

### UpgradeIsNonInvasiveAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeIsNonInvasiveAuditTests` — 2 tests. Category: SeedState.

| Test                                                                | Kind   | Verifies                                                                  |
|---------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `AUsedDatabaseGainsNoUserCaseOrTransactionAsync`                    | Theory | A used database gains no user case or transaction.                        |
| `EveryPreExistingRowIsUnchangedAndEveryAddedRowIsAccountedForAsync` | Theory | Every pre existing row is unchanged and every added row is accounted for. |

### MasterMigrationVersionsParityTests

`Jube.Test.Audit.Platform.Migrations.MasterMigrationVersionsParityTests` — 2 tests. Category: Unit.

| Test                                                                                 | Kind | Verifies                                                                                           |
|--------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------|
| `EveryMasterMigrationIsStillPresentWithTheSameClassNameExceptTheRemovedRagMigration` | Fact | Every master migration is still present with the same class name except the removed rag migration. |
| `MigrationVersionsAreUnique`                                                         | Fact | Migration versions are unique.                                                                     |

### MigrationClassShapeAuditTests

`Jube.Test.Audit.Platform.Migrations.MigrationClassShapeAuditTests` — 2 tests. Category: Unit.

| Test                                              | Kind | Verifies                                                  |
|---------------------------------------------------|------|-----------------------------------------------------------|
| `EveryMigrationIsConcreteAndDeclaresItsOwnUpBody` | Fact | Every migration is concrete and declares its own up body. |
| `TheFiveBranchMigrationsRunInTheDeclaredOrder`    | Fact | The five branch migrations run in the declared order.     |

### NoDestructiveStatementsConventionTests

`Jube.Test.Audit.Platform.Migrations.NoDestructiveStatementsConventionTests` — 1 test. Category: Unit.

| Test                                                              | Kind | Verifies                                                                   |
|-------------------------------------------------------------------|------|----------------------------------------------------------------------------|
| `EveryDestructiveStatementUnderTheBranchMigrationsIsAReviewedOne` | Fact | Every destructive statement under the branch migrations is a reviewed one. |

### UpgradeCaseFilesAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeCaseFilesAuditTests` — 2 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                             | Kind | Verifies                                                                |
|------------------------------------------------------------------|------|-------------------------------------------------------------------------|
| `EveryCaseFileHasAParentNoteOfTheSameCaseAndKeepsItsBytesAsync`  | Fact | Every case file has a parent note of the same case and keeps its bytes. |
| `RunningTheMigrationsAgainAddsNoSecondParentNoteForTheFileAsync` | Fact | Running the migrations again adds no second parent note for the file.   |

### UpgradeDuplicateApprovalsAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeDuplicateApprovalsAuditTests` — 1 test. Category: Service.

| Test                                                                     | Kind | Verifies                                                                       |
|--------------------------------------------------------------------------|------|--------------------------------------------------------------------------------|
| `TheMasterSchemaRefusesADuplicateApprovalSoTheUpgradeNeverMeetsOneAsync` | Fact | The master schema refuses a duplicate approval so the upgrade never meets one. |

### UpgradeGrantsAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeGrantsAuditTests` — 1 test. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                                      | Kind | Verifies                                                                         |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `TheUpgradedDatabaseHoldsTheSameNumberOfTablesAsAFreshlyMigratedOneAsync` | Fact | The upgraded database holds the same number of tables as a freshly migrated one. |

### UpgradeKeepsApprovalHistoryAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeKeepsApprovalHistoryAuditTests` — 3 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                                        | Kind | Verifies                                                                           |
|-----------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheApprovedAndRejectedRowsKeepTheirStateUserAndNoteAsync`                  | Fact | The approved and rejected rows keep their state user and note.                     |
| `TheResolverGivesTheSameAnswersMasterGaveWithOneApprovalRequiredAsync`      | Fact | The resolver gives the same answers master gave with one approval required.        |
| `TheApprovedRowCarriesTheRequirementOfOneAndTheRejectedRowCarriesNoneAsync` | Fact | The approved row carries the requirement of one and the rejected row carries none. |

### UpgradeKeepsOperationalRowsAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeKeepsOperationalRowsAuditTests` — 4 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                                          | Kind | Verifies                                                                           |
|-------------------------------------------------------------------------------|------|------------------------------------------------------------------------------------|
| `TheArchiveRowKeepsItsIdPayloadElevationCountAndEntryGuidAsync`               | Fact | The archive row keeps its id payload elevation count and entry guid.               |
| `TheArchiveKeyRowsOfTheArchiveSurviveAsync`                                   | Fact | The archive key rows of the archive survive.                                       |
| `TheCaseItsEventsNoteAndFileBytesSurviveAsync`                                | Fact | The case its events note and file bytes survive.                                   |
| `RunningTheMigrationsAgainChangesNoOperationalRowAndDuplicatesNoVersionAsync` | Fact | Running the migrations again changes no operational row and duplicates no version. |

### UpgradeKeepsSignInDataAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeKeepsSignInDataAuditTests` — 3 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                   | Kind | Verifies                                                   |
|--------------------------------------------------------|------|------------------------------------------------------------|
| `ThePasswordHashIsByteIdenticalAndStillVerifiesAsync`  | Fact | The password hash is byte identical and still verifies.    |
| `TheUserIsNotLockedAndKeepsItsTwoRolePermissionsAsync` | Fact | The user is not locked and keeps its two role permissions. |
| `TheApiKeyRowIsLiveWithTheSameHashAsync`               | Fact | The api key row is live with the same hash.                |

### UpgradeModelColumnsAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeModelColumnsAuditTests` — 1 test. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                           | Kind   | Verifies                                                             |
|----------------------------------------------------------------|--------|----------------------------------------------------------------------|
| `AModelKeepsItsActiveStateNameAndXPathsThroughTheUpgradeAsync` | Theory | A model keeps its active state name and x paths through the upgrade. |

### UpgradeRenamedTablesAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeRenamedTablesAuditTests` — 2 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                   | Kind   | Verifies                                                  |
|--------------------------------------------------------|--------|-----------------------------------------------------------|
| `TheMasterTableNamesNoLongerExistAfterTheUpgradeAsync` | Theory | The master table names no longer exist after the upgrade. |
| `TheRowsOfTheRenamedTablesSurviveWithTheirValuesAsync` | Fact   | The rows of the renamed tables survive with their values. |

### UpgradeResponseElevationAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradeResponseElevationAuditTests` — 3 tests. Category: Service. Collection:
MasterUpgradeCollection.

| Test                                                | Kind   | Verifies                                              |
|-----------------------------------------------------|--------|-------------------------------------------------------|
| `TheElevationColumnBecomesAnIntegerAsync`           | Fact   | The elevation column becomes an integer.              |
| `AFractionalElevationIsRoundedAndKeepsItsRuleAsync` | Theory | A fractional elevation is rounded and keeps its rule. |
| `ANullElevationStaysNullAndNoRuleIsLostAsync`       | Fact   | A null elevation stays null and no rule is lost.      |

### UpgradedSchemaEqualsFreshSchemaAuditTests

`Jube.Test.Audit.Platform.Migrations.UpgradedSchemaEqualsFreshSchemaAuditTests` — 2 tests. Category: Service.
Collection: MasterUpgradeCollection.

| Test                                                             | Kind | Verifies                                                              |
|------------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `TheUpgradedDatabaseHasTheSameColumnsAsAFreshlyMigratedOneAsync` | Fact | The upgraded database has the same columns as a freshly migrated one. |
| `TheUpgradedDatabaseHasTheSameIndexesAsAFreshlyMigratedOneAsync` | Fact | The upgraded database has the same indexes as a freshly migrated one. |

## Preservation

### HostilePackageAuditTests

`Jube.Test.Audit.Platform.Preservation.HostilePackageAuditTests` — 7 tests. Category: Unit.

| Test                                                             | Kind   | Verifies                                                                      |
|------------------------------------------------------------------|--------|-------------------------------------------------------------------------------|
| `AValidCurrentFormatPackageReadsBackWithItsGuid`                 | Fact   | A valid current format package reads back with its guid.                      |
| `AFlippedCiphertextByteIsRefused`                                | Fact   | A flipped ciphertext byte is refused.                                         |
| `AFlippedSaltByteIsRefused`                                      | Fact   | A flipped salt byte is refused.                                               |
| `ATruncatedPackageIsRefused`                                     | Theory | A truncated package is refused.                                               |
| `TheWrongPasswordIsRefused`                                      | Fact   | The wrong password is refused.                                                |
| `AnIterationCountOutsideTheAcceptedRangeIsRefused`               | Theory | An iteration count outside the accepted range is refused.                     |
| `APackageDeclaringMoreThanTheBoundIsRefusedAndOneWithinItIsRead` | Fact   | A package declaring more than the bound is refused and one within it is read. |

### ImportFailureAuditTests

`Jube.Test.Audit.Platform.Preservation.ImportFailureAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                            | Kind | Verifies                                                              |
|-----------------------------------------------------------------|------|-----------------------------------------------------------------------|
| `ACorruptedPackageIsRefusedAndTheTenantKeepsEveryRowItHadAsync` | Fact | A corrupted package is refused and the tenant keeps every row it had. |

### ImportPrivilegeAuditTests

`Jube.Test.Audit.Platform.Preservation.ImportPrivilegeAuditTests` — 1 test. Category: Service. Collection: Database.

| Test                                                                                | Kind | Verifies                                                                                      |
|-------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `APackageCarryingARoleWithAPermissionTheImporterLacksIsRefusedAndWritesNoRoleAsync` | Fact | A package carrying a role with a permission the importer lacks is refused and writes no role. |

### JempPasswordBoundaryAuditTests

`Jube.Test.Audit.Platform.Preservation.JempPasswordBoundaryAuditTests` — 2 tests. Category: Unit.

| Test                                                | Kind   | Verifies                                                     |
|-----------------------------------------------------|--------|--------------------------------------------------------------|
| `ThePasswordMustBeAtLeastTwelveCharactersOfAnyKind` | Theory | The password must be at least twelve characters of any kind. |
| `EncryptingWithAShortPasswordThrowsInvalidPassword` | Fact   | Encrypting with a short password throws invalid password.    |

### MasterActivationRulePackageAuditTests

`Jube.Test.Audit.Platform.Preservation.MasterActivationRulePackageAuditTests` — 2 tests. Category: Unit.

| Test                                                                                         | Kind   | Verifies                                                                                                                                                                                |
|----------------------------------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnActivationRuleWrittenByMasterWithAFloatingPointElevationIsRefusedWholeAndNeverPartlyRead` | Theory | An activation rule whose response elevation is stored as a floating point number, as an export package from the earlier release stores it, is refused as a whole and never partly read. |
| `AnActivationRuleWrittenWithAnIntegerElevationReadsBack`                                     | Fact   | An activation rule whose response elevation is an integer reads back with that elevation.                                                                                               |

### MasterEnvelopeReadAuditTests

`Jube.Test.Audit.Platform.Preservation.MasterEnvelopeReadAuditTests` — 2 tests. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                      |
|--------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------|
| `AMasterFormatPackageWithAShortPasswordIsReadWithItsPayloadIntactAndNoOptions` | Fact | A master format package with a short password is read with its payload intact and no options. |
| `AMasterFormatPackageIsRefusedWhenTheSaltDoesNotMatch`                         | Fact | A master format package is refused when the salt does not match.                              |

### MasterModelPackageAuditTests

`Jube.Test.Audit.Platform.Preservation.MasterModelPackageAuditTests` — 1 test. Category: Unit.

| Test                                                                           | Kind | Verifies                                                                                    |
|--------------------------------------------------------------------------------|------|---------------------------------------------------------------------------------------------|
| `AModelWrittenByMasterWithRetiredKeysReadsWithTheSurroundingPropertiesInPlace` | Fact | A model written by master with retired keys reads with the surrounding properties in place. |

### MasterPermissionPackageAuditTests

`Jube.Test.Audit.Platform.Preservation.MasterPermissionPackageAuditTests` — 2 tests. Category: Unit.

| Test                                                                                                 | Kind | Verifies                                                                                                                                                  |
|------------------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnOldPackageWithTileAndParameterGrantsReadsWithTheSurroundingGrantsInPlaceAndTheChildGrantsDropped` | Fact | An older package carrying tile and parameter grants at keys 9 and 10 reads with the visualisation and model grants in place and the child grants dropped. |
| `AnExportCarriesNothingAtTheRetiredTileAndParameterGrantKeys`                                        | Fact | An export carries nothing at the retired tile and parameter grant keys 9 and 10.                                                                          |

### MasterPocoKeyParityTests

`Jube.Test.Audit.Platform.Preservation.MasterPocoKeyParityTests` — 3 tests. Category: Unit.

| Test                                                                                     | Kind | Verifies                                                                                                 |
|------------------------------------------------------------------------------------------|------|----------------------------------------------------------------------------------------------------------|
| `EveryMasterMessagePackKeyOfAPackageTypeKeepsItsPropertyAndTypeExceptTheDeclaredChanges` | Fact | Every master message pack key of a package type keeps its property and type except the declared changes. |
| `TheRetiredKeysAreNotReusedByAnyNewPropertyOfTheSameType`                                | Fact | The retired keys are not reused by any new property of the same type.                                    |
| `TheActivationRuleResponseElevationIsAnIntegerOnTheBranch`                               | Fact | The activation rule response elevation is an integer on the branch.                                      |

### PreservationRoundTripAuditTests

`Jube.Test.Audit.Platform.Preservation.PreservationRoundTripAuditTests` — 1 test. Category: Service. Collection:
Database.

| Test                                                                                   | Kind | Verifies                                                                                            |
|----------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `AModelExportedFromOneTenantIsImportedIntoAnotherWithTheSameNameAndANewIdAndGuidAsync` | Fact | A model exported from one tenant is imported into another with the same name and a new id and guid. |

## Security

### PermissionValidationAuditTests

`Jube.Test.Audit.Platform.Security.PermissionValidationAuditTests` — 3 tests. Category: Service. Collection: Database.

| Test                                                           | Kind | Verifies                                                            |
|----------------------------------------------------------------|------|---------------------------------------------------------------------|
| `ADeletedRolePermissionAndAnInactiveRoleEachShrinkTheSetAsync` | Fact | A deleted role permission and an inactive role each shrink the set. |
| `ALandlordHoldsEverySpecificationInTheDatabaseAsync`           | Fact | A landlord holds every specification in the database.               |
| `ABlockedUserHoldsNoPermissionAtAllAsync`                      | Fact | A blocked user holds no permission at all.                          |

### TokenValidityAuditTests

`Jube.Test.Audit.Platform.Security.TokenValidityAuditTests` — 5 tests. Category: Unit.

| Test                                                                      | Kind   | Verifies                                                                                 |
|---------------------------------------------------------------------------|--------|------------------------------------------------------------------------------------------|
| `ATokenIssuedStrictlyBeforeTheCutOffIsRevokedAndEqualIsNot`               | Theory | A token issued strictly before the cut off is revoked and equal is not.                  |
| `WithNoCutOffAnUnblockedUserIsNeverRevokedWhateverTheClaim`               | Fact   | With no cut off an unblocked user is never revoked whatever the claim.                   |
| `ABlockedUserIsRevokedEvenWithNoCutOff`                                   | Fact   | A blocked user is revoked even with no cut off.                                          |
| `AnUnparsableClaimFallsBackToTheIssuedAtTime`                             | Fact   | An unparsable claim falls back to the issued at time.                                    |
| `AnUnparsableClaimWithNoIssuedAtTimeCountsAsIssuedAtTheEpochAndIsRevoked` | Fact   | An unparsable claim with no issued at time counts as issued at the epoch and is revoked. |

### TokenValidityRevocationAuditTests

`Jube.Test.Audit.Platform.Security.TokenValidityRevocationAuditTests` — 2 tests. Category: Service. Collection:
Database.

| Test                                                                      | Kind | Verifies                                                                         |
|---------------------------------------------------------------------------|------|----------------------------------------------------------------------------------|
| `TheRevocationCutOffNeverMovesBackAndMovesForwardOnALaterRevocationAsync` | Fact | The revocation cut off never moves back and moves forward on a later revocation. |
| `RevokingAnEmptyNameChangesNothingAndDoesNotThrowAsync`                   | Fact | Revoking an empty name changes nothing and does not throw.                       |

### TokenValiditySessionStateAuditTests

`Jube.Test.Audit.Platform.Security.TokenValiditySessionStateAuditTests` — 7 tests. Category: Service. Collection:
Database.

| Test                                                              | Kind   | Verifies                                                                  |
|-------------------------------------------------------------------|--------|---------------------------------------------------------------------------|
| `AnActiveUserIsNotBlockedAndHasNoCutOffAsync`                     | Fact   | An active user is not blocked and has no cut off.                         |
| `APasswordLockedUserIsBlockedAsync`                               | Fact   | A password locked user is blocked.                                        |
| `AnInactiveUserIsBlockedAsync`                                    | Fact   | An inactive user is blocked.                                              |
| `ASoftDeletedUserIsBlockedAsync`                                  | Fact   | A soft deleted user is blocked.                                           |
| `AnUnknownNameIsReportedAsNotBlockedWithNoCutOffAsMasterDidAsync` | Fact   | An unknown name is reported as not blocked with no cut off as master did. |
| `ANullOrEmptyNameReturnsNoStateWithoutAQueryAsync`                | Theory | A null or empty name returns no state without a query.                    |
| `TheBatchLookupReturnsOnlyKnownNamesWithTheirBlockedStateAsync`   | Fact   | The batch lookup returns only known names with their blocked state.       |

## Startup

### ClientShellFallbackAuditTests

`Jube.Test.Audit.Platform.Startup.ClientShellFallbackAuditTests` — 6 tests. Category: Service. Collection: Database.

| Test                                                                  | Kind   | Verifies                                                                                                                                                                                                                                                  |
|-----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AnAnonymousClientRouteNeverReturnsProtectedDataAsync`                | Fact   | An anonymous client route never returns protected data.                                                                                                                                                                                                   |
| `AnUnknownApiPathIsNeverAnsweredWithTheClientShellAsync`              | Fact   | An unknown api path is never answered with the client shell.                                                                                                                                                                                              |
| `ADisguisedApiPathIsAnsweredNotFoundAndNeverTheClientShellAsync`      | Theory | A path that names an api segment once decoded and normalised (a blank, tab or empty segment before it, a path parameter, a dot segment) is answered 404 to an anonymous caller and to a signed-in one, never with the client shell.                       |
| `APathThatIsNotAClientRouteIsAnsweredNotFoundWhateverTheRefererAsync` | Theory | A path that is not a route of the client (an unknown address, a parameter that fails its pattern, a retired Razor page address) is answered 404 without the client shell to an anonymous and to a signed-in caller, with a Referer naming an api address. |
| `ADeepLinkToAClientRouteIsAnsweredTheClientShellAsync`                | Theory | A deep link to a client route is answered 200 with the client shell, whatever the Referer.                                                                                                                                                                |
| `APathWithAFileExtensionIsNotServedTheClientShellAsync`               | Fact   | A path with a file extension is not served the client shell.                                                                                                                                                                                              |

### HostAndCacheAuditTests

`Jube.Test.Audit.Platform.Startup.HostAndCacheAuditTests` — 4 tests. Category: Service. Collection: Database.

| Test                                                                          | Kind   | Verifies                                                                                                                                                                                                     |
|-------------------------------------------------------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `AHostTheDeploymentDoesNotNameIsRefusedWithBadRequestBeforeAnythingRunsAsync` | Theory | A Host header that names a host outside AllowedHosts is refused with an empty 400 on the API, the root and a client route.                                                                                   |
| `ABooleanConditionInTheHostGetsTheSameEmptyRefusalWhetherTrueOrFalseAsync`    | Theory | A Host header carrying a true or a false SQL condition, as ZAP's boolean injection rule sends it, gets the same empty 400 on WirePasswordHash either way, so nothing in the answer depends on the condition. |
| `TheMachinesOwnNamesAreAnsweredOnAnyPortAsync`                                | Theory | With the default AllowedHosts, localhost, 127.0.0.1 and [::1] on any port reach the application.                                                                                                             |
| `AnApiAnswerIsNeverStorableWhetherRefusedOrServedAsync`                       | Fact   | A refused, a served and an unmatched API answer all carry Cache-Control: no-store.                                                                                                                           |

### MiddlewareOrderConventionTests

`Jube.Test.Audit.Platform.Startup.MiddlewareOrderConventionTests` — 1 test. Category: Unit.

| Test                                                 | Kind | Verifies                                                    |
|------------------------------------------------------|------|-------------------------------------------------------------|
| `TheRequestPipelineKeepsTheMiddlewareOrderMasterHad` | Fact | The request pipeline keeps the middleware order master had. |

### MiddlewareOrderObservedAuditTests

`Jube.Test.Audit.Platform.Startup.MiddlewareOrderObservedAuditTests` — 2 tests. Category: Service. Collection: Database.

| Test                                                                                         | Kind | Verifies                                                                                               |
|----------------------------------------------------------------------------------------------|------|--------------------------------------------------------------------------------------------------------|
| `HardeningRunsBeforeAuthenticationSoANulInTheQueryIsRefusedWith400ForAnAnonymousCallerAsync` | Fact | Hardening runs before authentication so a nul in the query is refused with400 for an anonymous caller. |
| `AuthenticationRunsBeforeTheEmptyBodyGuardSoAnAnonymousEmptyPostIsUnauthorisedAsync`         | Fact | Authentication runs before the empty body guard so an anonymous empty post is unauthorised.            |

### NonInvokeBranchConventionTests

`Jube.Test.Audit.Platform.Startup.NonInvokeBranchConventionTests` — 2 tests. Category: Unit.

| Test                                      | Kind   | Verifies                                        |
|-------------------------------------------|--------|-------------------------------------------------|
| `TheseMiddlewaresRunOnlyOffTheInvokePath` | Theory | These middlewares run only off the invoke path. |
| `TheseMiddlewaresApplyToTheInvokePathToo` | Theory | These middlewares apply to the invoke path too. |

### PlatformHoldMiddlewareBehaviourAuditTests

`Jube.Test.Audit.Platform.Startup.PlatformHoldMiddlewareBehaviourAuditTests` — 3 tests. Category: Unit. Collection:
PlatformHoldGate.

| Test                                                                                        | Kind | Verifies                                                                                            |
|---------------------------------------------------------------------------------------------|------|-----------------------------------------------------------------------------------------------------|
| `WhileHeldAnApiRequestIsAnsweredWith503AndTheHoldHeadersWithoutReachingAuthenticationAsync` | Fact | While held an api request is answered with503 and the hold headers without reaching authentication. |
| `WhileHeldAnEndpointMarkedAllowedAndANonApiPathPassThroughAsync`                            | Fact | While held an endpoint marked allowed and a non api path pass through.                              |
| `WhenNotHeldEveryRequestPassesThroughAsync`                                                 | Fact | When not held every request passes through.                                                         |

### PlatformHoldPositionAuditTests

`Jube.Test.Audit.Platform.Startup.PlatformHoldPositionAuditTests` — 1 test. Category: Unit.

| Test                                                                   | Kind | Verifies                                                                        |
|------------------------------------------------------------------------|------|---------------------------------------------------------------------------------|
| `ThePlatformHoldMiddlewareIsPlacedAfterRoutingAndBeforeAuthentication` | Fact | The platform hold middleware is placed after routing and before authentication. |

### ProgramConnectionLimitAuditTests

`Jube.Test.Audit.Platform.Startup.ProgramConnectionLimitAuditTests` — 1 test. Category: Unit.

| Test                                                                     | Kind   | Verifies                                                                               |
|--------------------------------------------------------------------------|--------|----------------------------------------------------------------------------------------|
| `TheLimitFallsBackToTenThousandOnJunkAndMeansUnlimitedForZeroOrNegative` | Theory | The limit falls back to ten thousand on junk and means unlimited for zero or negative. |
