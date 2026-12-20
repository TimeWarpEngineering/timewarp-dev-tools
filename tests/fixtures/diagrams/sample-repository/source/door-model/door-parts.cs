#region Purpose
// The types the door-parts class model draws, so a drawn class links to its Repo Explorer pane.
#endregion

#region Design
// Task 028. Door, Lock and SmartLock sit in the class model's own folder, so each resolves to exactly
// one mapped type. Finish is not declared here: door-contracts declares two, so it resolves to none.
#endregion

namespace Door.Parts;

public sealed class Door;

public class Lock;

public sealed class SmartLock : Lock;
