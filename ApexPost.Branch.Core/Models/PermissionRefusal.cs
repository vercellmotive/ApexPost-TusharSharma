namespace ApexPost.Branch.Models;

/// <summary>What it means that a permission is still missing after the app asked for it.</summary>
public enum PermissionRefusal
{
    /// <summary>The question was closed without an answer. It can be asked again.</summary>
    NotAnswered,

    /// <summary>Refused, and Android would ask again.</summary>
    Once,

    /// <summary>Refused for good: the system shows no question any more, so only its settings can change the answer.</summary>
    ForGood,
}

public static class PermissionRefusals
{
    /// <summary>
    /// Android gives one answer, "denied", for all three. What tells them apart is whether it wants the app to explain itself
    /// (ShouldShowRequestPermissionRationale): only after a refusal, and no more after a refusal for good. So when it does not,
    /// an earlier refusal decides: without one, the question was only closed.
    /// </summary>
    /// <param name="wantsReason">Whether Android wants a reason now, after the question.</param>
    /// <param name="refusedBefore">Whether it wanted one before the question, or after an earlier one.</param>
    /// <param name="asksAgain">False on Windows, which has no second question.</param>
    public static PermissionRefusal Read(bool wantsReason, bool refusedBefore, bool asksAgain) =>
        wantsReason ? PermissionRefusal.Once
        : refusedBefore || !asksAgain ? PermissionRefusal.ForGood
        : PermissionRefusal.NotAnswered;
}
