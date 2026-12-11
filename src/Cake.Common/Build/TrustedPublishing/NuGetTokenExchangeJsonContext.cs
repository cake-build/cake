// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.Json.Serialization;

namespace Cake.Common.Build.TrustedPublishing;

/// <summary>
/// Source-generated JSON serialization context for NuGet token exchange HTTP payloads.
/// </summary>
[JsonSerializable(typeof(NuGetTokenExchangeRequest))]
[JsonSerializable(typeof(NuGetTokenExchangeResponse))]
[JsonSerializable(typeof(NuGetTokenErrorResponse))]
internal partial class NuGetTokenExchangeJsonContext : JsonSerializerContext
{
}
