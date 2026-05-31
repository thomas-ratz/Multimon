using System.Text.Json;
using System.Text.Json.Serialization;
using Multimon.Core.Models;

namespace Multimon.Platform.Windows.Storage;

/// <summary>Serializes a <see cref="Hotkey"/> as a compact string such as "Ctrl+Alt+1".</summary>
public sealed class HotkeyJsonConverter : JsonConverter<Hotkey>
{
    public override Hotkey? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        return Hotkey.TryParse(text, out var hotkey) ? hotkey : null;
    }

    public override void Write(Utf8JsonWriter writer, Hotkey value, JsonSerializerOptions options)
    {
        var parts = new List<string>(4);
        if (value.Ctrl) parts.Add("Ctrl");
        if (value.Alt) parts.Add("Alt");
        if (value.Shift) parts.Add("Shift");
        if (value.Win) parts.Add("Win");
        parts.Add(value.Key);
        writer.WriteStringValue(string.Join("+", parts));
    }
}
