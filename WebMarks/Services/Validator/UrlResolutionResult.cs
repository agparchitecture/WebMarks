using System;
using System.Collections.Immutable;


namespace WebMarks.Services.Validator;

public record UrlResolutionResult
{

    public string FinalUrl { get; init; } = "";
    public ImmutableList<string> RedirectChain { get; init; } = [];
    public TimeSpan TotalTime { get; init; }
    public bool HttpsUpgrade { get; init; }

    public UrlResolutionResult WithFinalUrl(string finalUrl) =>
        this with { FinalUrl = finalUrl };

    public UrlResolutionResult WithRedirectChain(ImmutableList<string> redirectChain) =>
        this with { RedirectChain = redirectChain };

    public UrlResolutionResult WithTotalTime(TimeSpan totalTime) =>
        this with { TotalTime = totalTime };

    public UrlResolutionResult WithHttpsUpgrade(bool httpsUpgrade) =>
        this with { HttpsUpgrade = httpsUpgrade };
}