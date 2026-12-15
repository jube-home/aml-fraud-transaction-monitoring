/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.AskJoobyConversation;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Exceptions.AskJoobyConversation;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.UploadScan.Models;
using Jube.UploadScan.Models;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyFileServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> conversationIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.AskJoobyFile.Where(w => conversationIds.Contains(w.AskJoobyConversationId!.Value))
                .DeleteAsync();
            await dbContext.AskJoobyConversation.Where(w => conversationIds.Contains(w.Id)).DeleteAsync();
        }

        private async Task<int> ConversationAsync(DbContext dbContext, string userName)
        {
            var tenant = await dbContext.UserInTenant.Where(w => w.User == userName).Select(s => s.TenantRegistryId)
                .FirstAsync();
            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyConversation
            {
                TenantRegistryId = tenant, Guid = Guid.NewGuid(), Title = $"{DatabaseFixture.Prefix}Files",
                CreatedDate = DateTime.UtcNow, CreatedUser = userName, Version = 1
            });
            conversationIds.Add(id);

            return id;
        }

        private static Task<AskJoobyFileService> ServiceAsync(DbContext dbContext, string userName)
        {
            return AskJoobyFileService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private static AskJoobyFileUploadRequestDto Upload(string name, byte[] content, string type = "text/plain")
        {
            return new AskJoobyFileUploadRequestDto { FileName = name, ContentType = type, Content = content };
        }

        private async Task<int> RowsAsync(int conversationId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.AskJoobyFile.CountAsync(w => w.AskJoobyConversationId == conversationId);
        }

        [Fact]
        public async Task AnAttachmentTheScanRefusesIsNotStoredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var conversationId = await ConversationAsync(dbContext, fx.Seed.UserWithPermission);

            foreach (var (outcome, code) in new[]
                     {
                         (UploadScanOutcome.Infected, "FileRejectedByScanner"),
                         (UploadScanOutcome.TimedOut, "FileScanUnavailable")
                     })
            {
                var service = await AskJoobyFileService.CreateAsync(dbContext, fx.Seed.UserWithPermission,
                    TestLog.NoOp, localizers, new NullServiceChangeBus(), TestLog.NoOp,
                    uploadScanGate: new DelegateUploadScanGate((_, _) => outcome));

                var refused = await Assert.ThrowsAsync<DtoValidationException>(() =>
                    service.UploadAsync(conversationId, Upload("notes.txt", [.. "hello world"u8])));

                refused.Result.Errors.Single().ErrorCode.Should().Be(code);
            }

            (await RowsAsync(conversationId)).Should().Be(0);
        }

        [Fact]
        public async Task ATextUploadIsStoredUnderTheTypeDecidedFromItsNameAndContentAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var conversationId = await ConversationAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.UploadAsync(conversationId,
                Upload("../../notes.txt", [.. "hello world"u8], "application/x-hostile"));

            saved.Name.Should().NotContain("/");
            saved.ContentType.Should().Be("text/plain");
            (await service.ListAsync(conversationId)).Should().ContainSingle(f => f.Id == saved.Id);
            var downloaded = await service.DownloadAsync(saved.Id);
            downloaded.Content.Should().Equal([.. "hello world"u8]);
        }

        [Fact]
        public async Task APdfStoresItsExtractedTextBesideItHiddenFromTheListAndRemovedWithItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var conversationId = await ConversationAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var pdf = AskJoobyAttachmentFixtures.OnePagePdf(AskJoobyAttachmentFixtures.Stream(
                    AskJoobyAttachmentFixtures.Ascii("BT /F1 10 Tf 10 700 Td (statement of account) Tj ET")),
                "", AskJoobyAttachmentFixtures.Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));

            var saved = await service.UploadAsync(conversationId, Upload("statement.pdf", pdf, "application/pdf"));

            var children = await dbContext.AskJoobyFile.Where(w => w.ParentAskJoobyFileId == saved.Id).ToListAsync();
            children.Should().NotBeEmpty();
            (await service.ListAsync(conversationId)).Should().ContainSingle().Which.Id.Should().Be(saved.Id);
            await Assert.ThrowsAsync<NotFoundException>(() => service.DownloadAsync(children[0].Id));
            await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(children[0].Id));

            await service.DeleteAsync(saved.Id);

            (await dbContext.AskJoobyFile.CountAsync(w => w.AskJoobyConversationId == conversationId && w.Deleted != 1))
                .Should().Be(0);
        }

        [Theory]
        [InlineData("picture.png", "<html><script>alert(1)</script></html>")]
        [InlineData("run.exe", "MZ")]
        [InlineData("statement.pdf", "not a pdf at all")]
        public async Task ARefusedUploadStoresNothingAsync(string name, string content)
        {
            await using var dbContext = fx.GetDbContext();
            var conversationId = await ConversationAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await ServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<DtoValidationException>(() => service.UploadAsync(conversationId,
                Upload(name, System.Text.Encoding.UTF8.GetBytes(content))));

            (await RowsAsync(conversationId)).Should().Be(0);
        }

        [Fact]
        public async Task AFileOrConversationOfAnotherUserOrTenantIsNotFoundAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var conversationId = await ConversationAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await (await ServiceAsync(dbContext, fx.Seed.UserWithPermission))
                .UploadAsync(conversationId, Upload("notes.txt", [.. "mine"u8]));

            foreach (var outsider in new[] { fx.Seed.UserWithPermissionNoApproval, fx.Seed.UserTenantB })
            {
                var service = await ServiceAsync(dbContext, outsider);

                await Assert.ThrowsAsync<NotFoundException>(() => service.DownloadAsync(saved.Id));
                await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(saved.Id));
                await Assert.ThrowsAsync<NotFoundException>(() =>
                    service.UploadAsync(conversationId, Upload("theirs.txt", [.. "theirs"u8])));
                (await service.ListAsync(conversationId)).Should().BeEmpty();
            }

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ServiceAsync(dbContext, fx.Seed.UserWithoutPermission)).DownloadAsync(saved.Id));
            (await RowsAsync(conversationId)).Should().Be(1);
        }
    }
}