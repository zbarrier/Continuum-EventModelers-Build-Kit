using System.Globalization;

using Continuum.CSharpFunctionalExtensions;

using Helpdesk.Web.Client.Shared;

namespace Helpdesk.Web.Components.Shared;

/// <summary>The state of a form whose command goes to a grain. A validation error is shown on its field, any other above the form.</summary>
/// <param name="logger">Logs a command that throws.</param>
/// <param name="fieldLabels">The label of each field, by the command's property name. The error messages use it too.</param>
public sealed class CommandForm(ILogger logger, IReadOnlyDictionary<string, string> fieldLabels) : FormState(fieldLabels)
{
    private readonly ErrorMessageLocalizer _fieldNames = new()
    {
        DisplayNameResolver = (target, _) => fieldLabels.GetValueOrDefault(target)
    };

    /// <summary>Runs <paramref name="command"/>; returns its response, or <see langword="null"/> when it failed.</summary>
    public async Task<TResponse?> SubmitAsync<TResponse>(Func<Task<Result<TResponse>>> command) where TResponse : class
    {
        Start();
        try
        {
            var result = await command();
            if (result.IsSuccess)
            {
                return result.Value;
            }

            ShowError(result.Error);
            return null;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A command failed.");
            SetError("This could not be saved. Try again in a moment.");
            return null;
        }
        finally
        {
            Finish();
        }
    }

    private void ShowError(Error error)
    {
        if (error is not ValidationError validation)
        {
            SetError(error.GetFormattedMessage());
            return;
        }

        foreach (var entry in validation.Entries)
        {
            SetFieldError(entry.Target, entry.GetFormattedMessage(CultureInfo.CurrentUICulture, _fieldNames));
        }
    }
}
