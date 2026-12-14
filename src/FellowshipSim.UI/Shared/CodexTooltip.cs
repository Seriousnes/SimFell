using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Fellowship.SDK.Client;

namespace FellowshipSim.UI.Shared;

public sealed record CodexTooltip(string Address, string Request)
{
    public const string AddressAttribute = "data-codex-tooltip";
    public const string RequestAttribute = "data-codex-request";

    public IReadOnlyDictionary<string, object> Attributes { get; } = new Dictionary<string, object>
    {
        [AddressAttribute] = Address,
        [RequestAttribute] = Request,
    };

    public static CodexTooltip Of<TRequest>(int id, TRequest request, JsonTypeInfo<TRequest> json) where TRequest : class =>
        new(new Uri(CodexAddresses.Origin, CodexAddresses.Tooltip(TooltipRequestTypes.TypeOf<TRequest>(), id)).AbsoluteUri,
            JsonSerializer.Serialize(request, json));
}
