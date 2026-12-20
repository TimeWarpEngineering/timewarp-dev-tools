#region Purpose
// Two finishes that share a name, so the class model's Finish matches several mapped types.
#endregion

#region Design
// Task 028. Neither is in the class model's folder or project, and two candidates in the repository
// are no link: the Diagrams page never guesses between namesakes.
#endregion

namespace Door.Contracts.Wood
{
  public enum Finish
  {
    Oak,
  }
}

namespace Door.Contracts.Metal
{
  public enum Finish
  {
    Steel,
  }
}
