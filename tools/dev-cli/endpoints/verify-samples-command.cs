#region Purpose
// Reports that this repository has no samples.
#endregion
#region Design
// The repository audit requires this route even without a samples directory.
#endregion

namespace DevCli.Commands;

[NuruRoute("verify-samples", Description = "Report sample availability")]
public sealed class VerifySamplesCommand : ICommand<Unit>
{
  internal sealed class Handler : IRequestHandler<VerifySamplesCommand, Unit>
  {
    private readonly ITerminal Terminal;

    public Handler(ITerminal terminal)
    {
      Terminal = terminal;
    }

    public ValueTask<Unit> Handle(VerifySamplesCommand command, CancellationToken ct)
    {
      Terminal.WriteLine("No samples in this repository");
      return ValueTask.FromResult(Unit.Value);
    }
  }
}
