#region Purpose
// One link a plugin contributes to another plugin's view of a repository node: its label, its kind
// and where it goes.
#endregion

#region Design
// Task 029. Label is the text a person reads (a diagram's name), Kind a short word or two for what
// it opens (a diagram kind's title), and Href a site-relative link the shell's router serves
// (/diagrams/class-model/…). The view that shows it renders a plain link, so middle-click and copy
// link work. A plain positional record with no constructor checks: TimeWarp.State's generated clone
// of a state that holds it builds it with default arguments and then copies the values in.
#endregion

namespace TimeWarp.DevTools;

public sealed record RelatedLink(string Label, string Kind, string Href);
