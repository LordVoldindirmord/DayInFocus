using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.AspNetCore.WebUtilities;
using System.Net;
using System.Text.RegularExpressions;

namespace DayInFocus.Tests;

internal sealed class TestMailbox : IEmailService
{
    internal object? Confirmation { get; private set; }

    /// <inheritdoc/>
    public Task<EmailSendResult> SendEmailAsync(
        string to,
        string subject,
        string body)
    {
        var link = Regex.Match(
            body,
            "href='([^']+)'"
        ).Groups[1].Value;
        var query = QueryHelpers.ParseQuery(new Uri(WebUtility.HtmlDecode(link)).Query);

        Confirmation = new { userId = query["userId"].ToString(), token = query["token"].ToString() };

        return Task.FromResult(new EmailSendResult { IsSent = true });
    }
}