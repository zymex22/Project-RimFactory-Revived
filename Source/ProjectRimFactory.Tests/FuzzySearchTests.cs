using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.Tests
{
    public class FuzzySearchTests
    {
        [Theory]
        [InlineData("steel", "steel", 0.0)]
        [InlineData("steel", "steeel", 0.0)]
        [InlineData("steeel", "steel", 0.0)]
        [InlineData("steel", "Steel", 0.2)]
        [InlineData("steel", "stxeal", 0.2)]
        [InlineData("steel", "cloth", 1.0)]
        public void NormalizedStrengthReturnsCurrentEditScore(string source, string target, double expected)
        {
            Assert.Equal(expected, source.NormalizedFuzzyStrength(target), precision: 10);
        }

        [Fact]
        public void OneSubstitutionInFourLettersIsAtTheStrongCutoff()
        {
            Assert.Equal(FuzzySearch.Strength.Strong, "rice".NormalizedFuzzyStrength("rise"));
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("", "steel")]
        [InlineData("steel", "")]
        public void NormalizedStrengthIsUndefinedWhenEitherStringIsEmpty(string source, string target)
        {
            Assert.True(double.IsNaN(source.NormalizedFuzzyStrength(target)));
        }

        [Theory]
        [InlineData("abcd", "bcda", 0.5)]
        [InlineData("steel", "steeel", 1.0 / 6.0)]
        [InlineData("", "steel", 1.0)]
        public void RawStrengthUsesTheDistanceUpperBound(string source, string target, double expected)
        {
            Assert.Equal(expected, source.FuzzyStrength(target), precision: 10);
        }

        [Fact]
        public void RawStrengthIsUndefinedForIdenticalStrings()
        {
            Assert.True(double.IsNaN("steel".FuzzyStrength("steel")));
        }
    }
}
