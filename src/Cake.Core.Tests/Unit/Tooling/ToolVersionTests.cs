// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using Cake.Core.Tooling;
using Xunit;

namespace Cake.Core.Tests.Unit.Tooling;

public sealed class ToolVersionTests
{
    public sealed class TheConstructor
    {
        [Fact]
        public void Should_Throw_If_Major_Is_Negative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ToolVersion(-1));
        }

        [Fact]
        public void Should_Default_Minor_And_Patch_To_Zero()
        {
            var version = new ToolVersion(7);

            Assert.Equal(7, version.Major);
            Assert.Equal(0, version.Minor);
            Assert.Equal(0, version.Patch);
            Assert.Equal("7.0.0", version.VersionString);
        }
    }

    public sealed class TheCreateMethod
    {
        [Fact]
        public void Should_Create_From_Generic_Integer_Parts()
        {
            var version = ToolVersion.Create(7, 1, 2);

            Assert.Equal(new ToolVersion(7, 1, 2), version);
        }

        [Fact]
        public void Should_Throw_If_Generic_Part_Is_Negative()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ToolVersion.Create(-1));
        }
    }

    public sealed class TheParseMethod
    {
        [Theory]
        [InlineData("7", 7, 0, 0, null, null)]
        [InlineData("7.1", 7, 1, 0, null, null)]
        [InlineData("7.0.1", 7, 0, 1, null, null)]
        [InlineData("7.0.1-beta.1+meta", 7, 0, 1, "beta.1", "meta")]
        public void Should_Parse_Shorthand_And_SemVer_Strings(string value, int major, int minor, int patch, string preRelease, string meta)
        {
            var parsed = ToolVersion.Parse(value, null);

            Assert.Equal(new ToolVersion(major, minor, patch, preRelease, meta), parsed);
            Assert.Equal(value, parsed.VersionString);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-version")]
        public void Should_Throw_For_Invalid_Strings(string value)
        {
            Assert.Throws<FormatException>(() => ToolVersion.Parse(value, null));
        }

        [Fact]
        public void TryParse_Should_Return_False_And_Null_For_Invalid_Strings()
        {
            Assert.False(ToolVersion.TryParse("nope", null, out var result));
            Assert.Null(result);
        }
    }

    public sealed class ImplicitConversions
    {
        [Fact]
        public void Should_Convert_From_Int()
        {
            ToolVersion version = 7;

            Assert.Equal(new ToolVersion(7, 0, 0), version);
        }

        [Fact]
        public void Should_Convert_From_Decimal_Major()
        {
            ToolVersion version = 7m;

            Assert.Equal(new ToolVersion(7), version);
        }

        [Fact]
        public void Should_Convert_From_Decimal_Major_Minor()
        {
            ToolVersion version = 7.1m;

            Assert.Equal(new ToolVersion(7, 1), version);
        }

        [Fact]
        public void Should_Convert_From_Decimal_Preserving_Trailing_Zeros()
        {
            ToolVersion version = 7.10m;

            Assert.Equal(new ToolVersion(7, 10), version);
        }

        [Fact]
        public void Should_Convert_From_Decimal_With_Zero_Minor()
        {
            ToolVersion version = 7.0m;

            Assert.Equal(new ToolVersion(7, 0), version);
        }

        [Fact]
        public void Should_Throw_When_Converting_Negative_Decimal()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                ToolVersion unused = -1.0m;
            });
        }

        [Fact]
        public void Should_Convert_From_Int_Array()
        {
            ToolVersion empty = Array.Empty<int>();
            ToolVersion major = new[] { 7 };
            ToolVersion majorMinor = new[] { 7, 1 };
            ToolVersion full = new[] { 7, 0, 1 };
            ToolVersion fromNull = (int[])null;

            Assert.Equal(ToolVersion.Zero, empty);
            Assert.Equal(new ToolVersion(7), major);
            Assert.Equal(new ToolVersion(7, 1), majorMinor);
            Assert.Equal(new ToolVersion(7, 0, 1), full);
            Assert.Null(fromNull);
        }

        [Fact]
        public void Should_Throw_When_Int_Array_Has_More_Than_Three_Parts()
        {
            Assert.Throws<ArgumentException>(() =>
            {
                ToolVersion unused = new[] { 1, 2, 3, 4 };
            });
        }

        [Fact]
        public void Should_Convert_From_Tuples()
        {
            ToolVersion majorMinor = (7, 1);
            ToolVersion full = (7, 0, 1);

            Assert.Equal(new ToolVersion(7, 1), majorMinor);
            Assert.Equal(new ToolVersion(7, 0, 1), full);
        }

        [Fact]
        public void Should_Convert_From_Version()
        {
            ToolVersion version = new Version(7, 1, 2);
            ToolVersion fromNull = (Version)null;

            Assert.Equal(new ToolVersion(7, 1, 2), version);
            Assert.Null(fromNull);
        }

        [Fact]
        public void Should_Convert_From_String()
        {
            ToolVersion version = "7.1.2-beta";
            ToolVersion fromNull = (string)null;

            Assert.Equal(new ToolVersion(7, 1, 2, "beta"), version);
            Assert.Null(fromNull);
        }

        [Fact]
        public void Should_Throw_When_Converting_Invalid_String()
        {
            Assert.Throws<FormatException>(() =>
            {
                ToolVersion unused = "nope";
            });
        }
    }

    public sealed class Operators
    {
        [Fact]
        public void Should_Compare_Major_Versions()
        {
            ToolVersion six = 6;
            ToolVersion seven = 7;

            Assert.True(seven > six);
            Assert.True(six < seven);
            Assert.True(seven >= six);
            Assert.True(six <= seven);
            Assert.True(seven != six);
            Assert.False(seven == six);
            Assert.True(seven >= 7);
            Assert.True(six < GitVersion7());
        }

        [Fact]
        public void Should_Handle_Null_Comparisons()
        {
            ToolVersion version = null;

            Assert.True(version == null);
            Assert.False(version != null);
            Assert.False(version > null);
            Assert.False(version < null);
            Assert.True(version >= null);
            Assert.True(version <= null);
        }

        [Fact]
        public void Should_Ignore_Build_Metadata_When_Comparing()
        {
            var withMeta = ToolVersion.Parse("7.0.0+sha", null);
            var withoutMeta = new ToolVersion(7);

            Assert.Equal(0, withMeta.CompareTo(withoutMeta));
            Assert.True(withMeta >= withoutMeta);
            Assert.True(withMeta <= withoutMeta);
            Assert.False(withMeta.Equals(withoutMeta));
        }

        [Fact]
        public void Should_Rank_PreRelease_Below_Release()
        {
            var preRelease = ToolVersion.Parse("7.0.0-beta.1", null);
            ToolVersion release = 7;

            Assert.True(preRelease < release);
            Assert.True(release > preRelease);
        }

        [Fact]
        public void Should_Compare_PreRelease_As_Ordinal_Strings()
        {
            var beta10 = new ToolVersion(7, 0, 0, "beta.10");
            var beta2 = new ToolVersion(7, 0, 0, "beta.2");
            var betaC = new ToolVersion(7, 0, 0, "beta.c");
            var betaA = new ToolVersion(7, 0, 0, "beta.a");

            Assert.True(beta10 < beta2);
            Assert.Equal(1, betaC.CompareTo(betaA));
            Assert.Equal(-1, betaA.CompareTo(betaC));
        }

        [Fact]
        public void CompareTo_Object_Should_Return_One_For_Null()
        {
            IComparable version = new ToolVersion(7);

            Assert.Equal(1, version.CompareTo(null));
        }

        [Fact]
        public void CompareTo_Object_Should_Throw_For_Foreign_Type()
        {
            IComparable version = new ToolVersion(7);

            Assert.Throws<ArgumentException>(() => version.CompareTo("7.0.0"));
        }

        private static ToolVersion GitVersion7() => 7;
    }
}
