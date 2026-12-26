using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Content;
using OpenPKO.Logging;

namespace OpenPKO.Client.UI.Localization;

public partial class Localizer
{
    private const string FallbackLanguageId = "en";

    private const string FileExtension = ".json";

    private const string OtherCategory = "other";

    private static readonly IContentSource Source = new ResourceContentSource("res://UI/Localization");

    private static readonly IReadOnlyDictionary<string, object> EmptyArguments = new Dictionary<string, object>();

    private static readonly StringName TextKeyMeta = "text_key";

    private static readonly StringName PlaceholderKeyMeta = "placeholder_key";

    private static readonly StringName TooltipKeyMeta = "tooltip_key";

    private readonly Dictionary<Control, Dictionary<StringName, Binding>> _bindings = [];

    private readonly HashSet<string> _missingKeys = [];

    private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _texts = null!;

    private CultureInfo _culture = CultureInfo.InvariantCulture;

    public Localizer(string languageId)
    {
        Load(languageId);
    }

    public event Action? LanguageChanged;

    public string LanguageId { get; private set; } = FallbackLanguageId;

    public void Select(string languageId)
    {
        Load(languageId);

        foreach (var (control, bindings) in _bindings.ToList())
        {
            foreach (var (property, binding) in bindings.ToList())
            {
                Apply(control, property, binding);
            }
        }

        LanguageChanged?.Invoke();
    }

    public IReadOnlyList<string> ListLanguages()
    {
        return Source.List("")
            .Where(path => !path.Contains('/') && path.EndsWith(FileExtension, StringComparison.Ordinal))
            .Select(path => path[..^FileExtension.Length])
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    public string Text(string key, IReadOnlyDictionary<string, object>? arguments = null)
    {
        if (!_texts.TryGetValue(key, out var forms))
        {
            if (_missingKeys.Add(key))
            {
                Log.Warning($"the text key {key} is not in the language files");
            }

            return key;
        }

        var category = SelectPluralCategory(arguments);
        var text = forms.TryGetValue(category, out var form) ? form : forms.GetValueOrDefault(OtherCategory, key);

        return arguments == null ? text : PlaceholderPattern().Replace(text, match => FormatArgument(match, arguments));
    }

    public string Text(LocalizedText text)
    {
        return Text(text.Key, text.Arguments);
    }

    public void Bind(Control control, StringName property, LocalizedText text)
    {
        Bind(control, property, text.Key, () => text.Arguments ?? EmptyArguments);
    }

    public void Bind(Control control, StringName property, string key,
        Func<IReadOnlyDictionary<string, object>>? arguments = null)
    {
        if (!_bindings.TryGetValue(control, out var bindings))
        {
            bindings = [];
            _bindings[control] = bindings;

            control.Connect(Node.SignalName.TreeExiting, Callable.From(() => _bindings.Remove(control)),
                (uint)GodotObject.ConnectFlags.OneShot);
        }

        var binding = new Binding(key, arguments);

        bindings[property] = binding;

        Apply(control, property, binding);
    }

    public void Unbind(Control control, StringName property)
    {
        if (_bindings.TryGetValue(control, out var bindings))
        {
            bindings.Remove(property);
        }
    }

    public void Refresh(Control control)
    {
        if (!_bindings.TryGetValue(control, out var bindings))
        {
            return;
        }

        foreach (var (property, binding) in bindings)
        {
            Apply(control, property, binding);
        }
    }

    public void BindTree(Node root)
    {
        BindNode(root);

        foreach (var child in root.FindChildren("*", owned: false))
        {
            BindNode(child);
        }
    }

    public void BindNode(Node node)
    {
        if (node is not Control control)
        {
            return;
        }

        BindMeta(control, TextKeyMeta, Label.PropertyName.Text);
        BindMeta(control, PlaceholderKeyMeta, LineEdit.PropertyName.PlaceholderText);
        BindMeta(control, TooltipKeyMeta, Control.PropertyName.TooltipText);
    }

    private void BindMeta(Control control, StringName meta, StringName property)
    {
        if (control.HasMeta(meta))
        {
            Bind(control, property, control.GetMeta(meta).AsString());
        }
    }

    private void Apply(Control control, StringName property, Binding binding)
    {
        if (!GodotObject.IsInstanceValid(control))
        {
            _bindings.Remove(control);

            return;
        }

        control.Set(property, Text(binding.Key, binding.Arguments?.Invoke()));
    }

    private void Load(string languageId)
    {
        var texts = new Dictionary<string, IReadOnlyDictionary<string, string>>();
        var chain = ListFallbackChain(languageId);
        var loadedId = FallbackLanguageId;

        foreach (var id in chain.AsEnumerable().Reverse())
        {
            if (ReadFile(id) is not { } file)
            {
                continue;
            }

            foreach (var (key, forms) in file)
            {
                texts[key] = forms;
            }

            loadedId = id;
        }

        _texts = texts;
        _culture = FindCulture(loadedId);
        LanguageId = loadedId;
    }

    private static List<string> ListFallbackChain(string languageId)
    {
        var chain = new List<string> { languageId };

        if (languageId.IndexOf('-') is var dash and > 0)
        {
            chain.Add(languageId[..dash]);
        }

        chain.Add(FallbackLanguageId);

        return chain.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static CultureInfo FindCulture(string languageId)
    {
        try
        {
            return CultureInfo.GetCultureInfo(languageId);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.GetCultureInfo(FallbackLanguageId);
        }
    }

    private static Dictionary<string, IReadOnlyDictionary<string, string>>? ReadFile(string languageId)
    {
        var path = languageId + FileExtension;

        if (!Source.Exists(path))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(Source.Read(path).GetAwaiter().GetResult());

            return document.RootElement.EnumerateObject().ToDictionary(
                property => property.Name,
                property => ReadForms(property.Value));
        }
        catch (Exception exception) when (exception is JsonException or IOException or InvalidOperationException or ArgumentException)
        {
            Log.Error($"the language file {path} is not valid", exception);

            return null;
        }
    }

    private static IReadOnlyDictionary<string, string> ReadForms(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            return value.EnumerateObject().ToDictionary(form => form.Name, form => form.Value.GetString() ?? "");
        }

        return new Dictionary<string, string> { [OtherCategory] = value.GetString() ?? "" };
    }

    private string SelectPluralCategory(IReadOnlyDictionary<string, object>? arguments)
    {
        if (_culture.TwoLetterISOLanguageName != FallbackLanguageId ||
            arguments?.Values.FirstOrDefault(IsNumber) is not { } count)
        {
            return OtherCategory;
        }

        return Convert.ToDecimal(count, CultureInfo.InvariantCulture) == 1m ? "one" : OtherCategory;
    }

    private string FormatArgument(Match match, IReadOnlyDictionary<string, object> arguments)
    {
        if (!arguments.TryGetValue(match.Groups["name"].Value, out var value))
        {
            return match.Value;
        }

        var format = match.Groups["format"].Success ? match.Groups["format"].Value : null;

        return value is IFormattable formattable ? formattable.ToString(format, _culture) : value.ToString() ?? "";
    }

    private static bool IsNumber(object value)
    {
        return value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    [GeneratedRegex(@"\{(?<name>[a-z0-9-]+)(?::(?<format>[^}]+))?\}")]
    private static partial Regex PlaceholderPattern();

    private record Binding(string Key, Func<IReadOnlyDictionary<string, object>>? Arguments);
}
