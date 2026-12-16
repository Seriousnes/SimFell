using System.Text.Json;
using System.Text.Json.Serialization;
using Fellowship.SDK.Client;

namespace FellowshipSim.UI.Shared;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AbilityTooltipRequest))]
[JsonSerializable(typeof(TalentTooltipRequest))]
[JsonSerializable(typeof(AspectTooltipRequest))]
[JsonSerializable(typeof(SigilTooltipRequest))]
[JsonSerializable(typeof(ProtectiveEnchantTooltipRequest))]
[JsonSerializable(typeof(GlyphTooltipRequest))]
[JsonSerializable(typeof(EnchantTooltipRequest))]
[JsonSerializable(typeof(GemTooltipRequest))]
[JsonSerializable(typeof(ItemTooltipRequest))]
public sealed partial class CodexTooltipJson : JsonSerializerContext;
