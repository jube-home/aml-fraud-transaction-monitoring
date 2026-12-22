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

using System.Linq;
using FluentAssertions;
using Jube.Service.Query.CaseNarrative;
using Xunit;

namespace Jube.Test.Service.Query.CaseNarrative
{
    [Trait("Category", "Unit")]
    public sealed class CaseNarrativeTextTests
    {
        [Fact]
        public void CleanRemovesHeadingsRulesAndBoldAndKeepsTheWords()
        {
            var cleaned =
                CaseNarrativeText.Clean(
                    "# Case narrative\r\n\r\n---\r\n\r\n**Who.** The account is held by a private customer.\n\n\n\n__When.__ In March.");

            cleaned.Should().Be("Case narrative\n\nWho. The account is held by a private customer.\n\nWhen. In March.");
        }

        [Fact]
        public void CleanOfNothingIsEmpty()
        {
            CaseNarrativeText.Clean(null).Should().BeEmpty();
            CaseNarrativeText.Clean("  \n ").Should().BeEmpty();
        }

        [Theory]
        [InlineData("Here's the narrative, worked up from the case material.")]
        [InlineData("The analyst came back with the substantive write-up.")]
        [InlineData("Plain paragraph.\n\nWorth flagging: the journal did not return.")]
        [InlineData("Plain paragraph.\n\nNext step: have it re-pulled.")]
        [InlineData("Plain paragraph.\n\nOne practical next step: check it.")]
        [InlineData("I have written the narrative below.")]
        public void CommentaryAndGreetingsAreRefused(string text)
        {
            CaseNarrativeText.Problems(text).Should().ContainSingle(p => p.Contains("greeting"));
        }

        [Theory]
        [InlineData("The case analyst returned nothing at all, so I have no facts to build a narrative on.")]
        [InlineData("A payment was made. Let me go to the case's own records directly instead.")]
        [InlineData("The tools returned no files for the account.")]
        [InlineData("The specialist found a payment of about 400 euros.")]
        [InlineData("My reading of the payments is that they were structured.")]
        public void FirstPersonAndTalkOfTheToolsOrTheAnalystAgentAreRefused(string text)
        {
            CaseNarrativeText.Problems(text).Should().Contain(p => p.Contains("first person"));
        }

        [Fact]
        public void TheWordIInsideAnotherWordAndAnAnalystWhoReviewedTheCaseAreAccepted()
        {
            CaseNarrativeText
                .Problems(
                    "In Italy an analyst reviewed the case. The Imperial Bank was the recipient. No files were found for the account.")
                .Should().BeEmpty();
        }

        [Theory]
        [InlineData("The account is held by Ahmed I. Khan, a private customer.")]
        [InlineData("The payee was Tax Specialist Ltd, a firm of advisers.")]
        [InlineData("The payment was sent to a bank in ME and then returned.")]
        [InlineData("The payer, Henry VIII Holdings, took part in Phase I of the scheme.")]
        [InlineData("I. Khan opened the account in March.")]
        [InlineData("The tool used by the bank to screen payments flagged nothing.")]
        [InlineData("A specialist lender provided the funds.")]
        public void LegitimateTextWithInitialsNumeralsCodesAndCommonWordsIsAccepted(string text)
        {
            CaseNarrativeText.Problems(text).Should().BeEmpty();
        }

        [Theory]
        [InlineData("I'm unable to say who the payee was.")]
        [InlineData("The account was opened in March. I found three payments.")]
        [InlineData("We reviewed the account and our view is that it was structured.")]
        [InlineData("As an AI I cannot tell.")]
        [InlineData("The specialist agent could not be reached.")]
        [InlineData("The tool returned an error.")]
        public void FirstPersonAndAgentTalkInOtherFormsIsStillRefused(string text)
        {
            CaseNarrativeText.Problems(text).Should()
                .Contain(p => p.Contains("first person") || p.Contains("greeting"));
        }

        [Theory]
        [InlineData("- one\n- two")]
        [InlineData("1. one\n2. two")]
        [InlineData("• one")]
        public void BulletPointsAreRefused(string text)
        {
            CaseNarrativeText.Problems(text).Should().Contain(p => p.Contains("bullet"));
        }

        [Fact]
        public void ACodeBlockAndALongTextAreRefused()
        {
            CaseNarrativeText.Problems("```sql\nselect 1\n```").Should().Contain(p => p.Contains("code block"));
            CaseNarrativeText.Problems(Words(CaseNarrativeText.AllowedWords(CaseNarrativeText.DefaultSlippage) + 1))
                .Should().Contain(p => p.Contains("words where under"));
        }

        private static string Words(int count)
        {
            return string.Join(' ', Enumerable.Repeat("word", count));
        }

        [Fact]
        public void ANarrativeOverTheLengthAskedForIsAcceptedWithinTheSlippageAndRefusedBeyondIt()
        {
            CaseNarrativeText.AllowedWords(0.2).Should().Be(420);

            CaseNarrativeText.Problems(Words(CaseNarrativeText.TargetWords + 1)).Should().BeEmpty();
            CaseNarrativeText.Problems(Words(420)).Should().BeEmpty();
            CaseNarrativeText.Problems(Words(421)).Should().ContainSingle()
                .Which.Should().Be("it ran to 421 words where under 350 were asked for");
        }

        [Fact]
        public void ASlippageOfNothingEnforcesTheLengthAskedForAndAnUnreasonableOneIsHeldInRange()
        {
            CaseNarrativeText.Problems(Words(CaseNarrativeText.TargetWords), 0).Should().BeEmpty();
            CaseNarrativeText.Problems(Words(CaseNarrativeText.TargetWords + 1), 0).Should().ContainSingle();

            CaseNarrativeText.AllowedWords(-1).Should().Be(CaseNarrativeText.TargetWords);
            CaseNarrativeText.AllowedWords(50).Should().Be(CaseNarrativeText.TargetWords * 2);
            CaseNarrativeText.AllowedWords(double.NaN).Should().Be(420);
        }

        [Fact]
        public void ThePromptAsksForTheLengthThatTheSlippageIsMeasuredFrom()
        {
            CaseNarrativePrompt.Narrative.Should().Contain($"under {CaseNarrativeText.TargetWords} words");
        }

        [Fact]
        public void PlainProseThatMentionsAnAnalystIsAccepted()
        {
            CaseNarrativeText.Problems(
                    "On 4 March a payment of about 9,000 euros was made. An analyst reviewed the account the same day and the case remains open.\n\nIn the previous year four similar cases were closed.")
                .Should().BeEmpty();
        }

        [Fact]
        public void EmptyTextIsRefused()
        {
            CaseNarrativeText.Problems(string.Empty).Should().ContainSingle(p => p.Contains("empty"));
        }

        [Fact]
        public void TheRetryPromptRepeatsTheInstructionsAndNamesWhatWentWrong()
        {
            var prompt = CaseNarrativePrompt.Retry(["it used bullet points or numbered lists"]);

            prompt.Should().StartWith(CaseNarrativePrompt.Narrative).And
                .Contain("rejected because it used bullet points");
        }
    }
}