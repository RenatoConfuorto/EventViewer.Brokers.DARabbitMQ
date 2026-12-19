using System.Collections.Generic;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Import;
using Xunit;

namespace DARabbitMQ.Tests.Import
{
    /// <summary>
    /// Pack proposed in the "Event assignment" popup (spec 6.2, ATT-004) and when the "Missing definitions" popup opens.
    /// </summary>
    public class PackProposalBuilderTests
    {
        private static PackCandidate C(int value, string config = "Debug")
        {
            return new PackCandidate { Value = value, File = @"C:\p\Common.vcxproj", Configuration = config, Platform = "x64" };
        }

        [Fact]
        public void NoSavedValueNoCandidates_Default8()
        {
            PackProposal p = PackProposalBuilder.Build(null, null, null);
            Assert.Equal(8, p.Value);
            Assert.Null(p.Warning);
        }

        [Fact]
        public void CandidatesAgree_ProposedWithTheirFile()
        {
            PackProposal p = PackProposalBuilder.Build(null, null, new[] { C(1), C(1, "Release") });
            Assert.Equal(1, p.Value);
            Assert.Equal("Common.vcxproj", p.Source);
            Assert.False(p.CandidatesDiffer);
            Assert.Null(p.Warning);
            Assert.Equal(2, p.CandidateDescriptions.Count);
        }

        [Fact]
        public void CandidatesDiffer_UserMustChoose()
        {
            PackProposal p = PackProposalBuilder.Build(null, null, new[] { C(1), C(8, "Release"), C(1, "Test") });
            Assert.Equal(1, p.Value);
            Assert.True(p.CandidatesDiffer);
            Assert.NotNull(p.Warning);
        }

        [Fact]
        public void SavedValueWins_DifferentCandidatesOnlyWarn()
        {
            PackProposal p = PackProposalBuilder.Build(4, "user choice", new[] { C(1) });
            Assert.Equal(4, p.Value);
            Assert.Contains("saved", p.Source);
            Assert.NotNull(p.Warning);
            Assert.Null(PackProposalBuilder.Build(1, null, new[] { C(1) }).Warning);
        }

        [Fact]
        public void InvalidValuesAreIgnored()
        {
            Assert.Equal(8, PackProposalBuilder.Build(3, null, new[] { C(5) }).Value);
        }

        [Fact]
        public void MissingDefinitionsPopup_OpensForBlockingOrDuplicateItemsOnly()
        {
            var info = new MissingDefinition { Kind = MissingDefinitionKind.CommentStruct, IsInformational = true };
            var duplicate = new MissingDefinition { Kind = MissingDefinitionKind.DuplicateStruct, IsInformational = true };
            var blocking = new MissingDefinition { Kind = MissingDefinitionKind.Type };
            Assert.False(MissingDefinitionsPolicy.RequiresPopup(new List<MissingDefinition>()));
            Assert.False(MissingDefinitionsPolicy.RequiresPopup(new[] { info }));
            Assert.True(MissingDefinitionsPolicy.RequiresPopup(new[] { info, duplicate }));
            Assert.True(MissingDefinitionsPolicy.RequiresPopup(new[] { blocking }));
            Assert.True(MissingDefinitionsPolicy.IsInformationalOnly(info));
            Assert.False(MissingDefinitionsPolicy.IsInformationalOnly(duplicate));
        }
    }
}
