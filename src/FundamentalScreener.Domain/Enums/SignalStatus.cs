// Copyright (c) 2026 Bhushan Kamble
// Licensed under the MIT License. See LICENSE file in the project root for full license information.

namespace FundamentalScreener.Domain.Enums;

public enum SignalStatus
{
    Pass,
    Near,
    Fail
}

public static class SignalStatusExtensions
{
    public static string ToDisplayString(this SignalStatus status) => status switch
    {
        SignalStatus.Pass => "PASS",
        SignalStatus.Near => "NEAR",
        _ => "FAIL"
    };
}
