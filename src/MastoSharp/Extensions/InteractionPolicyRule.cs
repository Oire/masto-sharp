using System.Text.Json.Serialization;

namespace Oire.MastoSharp.Extensions;

/// <summary>
/// Who may do one kind of interaction with a post in GoToSocial's interaction policies
/// (<see cref="InteractionPolicy"/>): those approved at once, and those whose interaction waits
/// for the author's approval (<see cref="InteractionRequestsApi"/>). Anyone in neither list may
/// not do it at all.
/// </summary>
/// <remarks>
/// GoToSocial 0.20 renamed the lists from <c>always</c> and <c>with_approval</c> to
/// <c>automatic_approval</c> and <c>manual_approval</c>, sent both that version, and only the new
/// ones from 0.21; the rule reads either, and the library sends both, so it works with every
/// version.
/// </remarks>
public sealed record InteractionPolicyRule {
    private IReadOnlyList<InteractionPolicyValue>? automaticApproval;
    private IReadOnlyList<InteractionPolicyValue>? manualApproval;
    private IReadOnlyList<InteractionPolicyValue>? always;
    private IReadOnlyList<InteractionPolicyValue>? withApproval;

    /// <summary>
    /// Gets who may do it and is approved at once (<c>automatic_approval</c>, <c>always</c> before
    /// GoToSocial 0.20). Empty when nobody is.
    /// </summary>
    public IReadOnlyList<InteractionPolicyValue> AutomaticApproval {
        get => automaticApproval ?? always ?? [];
        init => automaticApproval = value;
    }

    /// <summary>
    /// Gets who may do it once the author approves (<c>manual_approval</c>, <c>with_approval</c>
    /// before GoToSocial 0.20). Empty when nobody may.
    /// </summary>
    public IReadOnlyList<InteractionPolicyValue> ManualApproval {
        get => manualApproval ?? withApproval ?? [];
        init => manualApproval = value;
    }

    // The names before GoToSocial 0.20, read into the lists above and never written back: the
    // lists write their own names, which read back the same.
    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal IReadOnlyList<InteractionPolicyValue>? Always {
        get => null;
        init => always = value;
    }

    [JsonInclude]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal IReadOnlyList<InteractionPolicyValue>? WithApproval {
        get => null;
        init => withApproval = value;
    }

    internal InteractionPolicyRuleBody ToBody() => new() {
        AutomaticApproval = AutomaticApproval,
        ManualApproval = ManualApproval,
        Always = AutomaticApproval,
        WithApproval = ManualApproval,
    };
}
