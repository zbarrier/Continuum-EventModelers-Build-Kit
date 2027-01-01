namespace Helpdesk.Web.Client.Shared;

/// <summary>Whether a form is being submitted, and the errors of the last time it was.</summary>
/// <param name="fieldLabels">The label of each field, by its property name. An error of any other property is shown above the form.</param>
public abstract class FormState(IReadOnlyDictionary<string, string> fieldLabels)
{
    private readonly Dictionary<string, string> _fieldErrors = [];

    /// <summary>Whether the form is being submitted.</summary>
    public bool Submitting { get; private set; }

    /// <summary>The error that no field shows, if any.</summary>
    public string? Error { get; private set; }

    public bool HasError(string field) => _fieldErrors.ContainsKey(field);

    public string? ErrorText(string field) => _fieldErrors.GetValueOrDefault(field);

    protected void Start()
    {
        Submitting = true;
        Error = null;
        _fieldErrors.Clear();
    }

    protected void Finish() => Submitting = false;

    protected void SetError(string message) => Error = Error is null ? message : $"{Error} {message}";

    protected void SetFieldError(string field, string message)
    {
        if (fieldLabels.ContainsKey(field))
        {
            _fieldErrors.TryAdd(field, message);
        }
        else
        {
            SetError(message);
        }
    }
}
