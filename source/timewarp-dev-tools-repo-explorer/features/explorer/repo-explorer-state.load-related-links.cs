#region Purpose
// Asks the registered related-link contributors about the type or slice on screen and keeps their
// answers for the pane.
#endregion

#region Design
// Task 029. The page dispatches this with RelatedNode.RequestFor of the node on screen whenever that
// node or the map changes, and again when a contributor raises LinksChanged (a live reload). Null
// (a pane that asks nothing) clears the answers. Every contributor is asked at once and each answer
// is awaited for at most RepoExplorerOptions.RelatedLinksTimeoutMilliseconds: a contributor that
// throws, or does not answer in that time, gives its group a one-line note and no links, and the
// others still show. Each contributor is invoked on the thread pool (Task.Run) and the time-out
// covers the whole invocation, so a contributor that works synchronously before it returns its task
// neither holds the renderer nor delays the other contributors, and still times out. The pane
// renders while this runs (the handler awaits off the renderer), so a slow contributor never holds
// the rest of the pane. A link whose Href is not site-relative (a
// single leading /) is dropped, so a contributor cannot put a javascript: or off-site link in the
// pane. Answers group by the contributor's Group, in registration order.
// RelatedLinksGeneration grows on each dispatch and the answers are kept only when no later
// dispatch started meanwhile. The state is read again after the await, since another action may
// have replaced the instance read before it.
#endregion

namespace TimeWarp.DevTools.RepoExplorer.Features.Explorer;

partial class RepoExplorerState
{
  public static class LoadRelatedLinksActionSet
  {
    public sealed class Action : IAction
    {
      public Action(RelatedLinkRequest relatedLinkRequest)
      {
        RelatedLinkRequest = relatedLinkRequest ?? throw new ArgumentNullException(nameof(relatedLinkRequest));
      }

      public RelatedLinkRequest RelatedLinkRequest { get; }
    }

    public sealed class Handler
    (
      IStore store,
      IEnumerable<IRelatedLinkContributor> relatedLinkContributors,
      IOptions<RepoExplorerOptions> repoExplorerOptions,
      ILogger<RepoExplorerState> logger
    ) : StateActionHandler<Action>(store)
    {
      private RepoExplorerState RepoExplorerState => Store.GetState<RepoExplorerState>();

      public override async ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        RelatedLinkRequest relatedLinkRequest = action.RelatedLinkRequest;
        long generation = ++RepoExplorerState.RelatedLinksGeneration;
        IRelatedLinkContributor[] contributors = [.. relatedLinkContributors];
        if (contributors.Length == 0)
        {
          RepoExplorerState.RelatedLinksKey = relatedLinkRequest.Key;
          RepoExplorerState.RelatedLinkGroups = [];
          return;
        }

        TimeSpan timeout = TimeSpan.FromMilliseconds(Math.Max(1, repoExplorerOptions.Value.RelatedLinksTimeoutMilliseconds));
        ContributorAnswer[] contributorAnswers = await Task.WhenAll(contributors.Select(relatedLinkContributor => AskAsync(relatedLinkContributor, relatedLinkRequest, timeout, logger, cancellationToken)));

        RepoExplorerState repoExplorerState = RepoExplorerState;
        if (repoExplorerState.RelatedLinksGeneration != generation)
        {
          return;
        }

        repoExplorerState.RelatedLinksKey = relatedLinkRequest.Key;
        repoExplorerState.RelatedLinkGroups =
        [
          .. contributorAnswers
            .GroupBy(contributorAnswer => contributorAnswer.Group, StringComparer.Ordinal)
            .Select
            (
              grouping => new RelatedLinkGroup
              (
                grouping.Key,
                [.. grouping.SelectMany(contributorAnswer => contributorAnswer.Links)],
                [.. grouping.Select(contributorAnswer => contributorAnswer.Failure).OfType<string>()]
              )
            ),
        ];
      }

      private static async Task<ContributorAnswer> AskAsync
      (
        IRelatedLinkContributor relatedLinkContributor,
        RelatedLinkRequest relatedLinkRequest,
        TimeSpan timeout,
        ILogger logger,
        CancellationToken cancellationToken
      )
      {
        string group = GroupOf(relatedLinkContributor);
        using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellationTokenSource.CancelAfter(timeout);
        try
        {
          CancellationToken contributorCancellationToken = cancellationTokenSource.Token;
          IReadOnlyList<RelatedLink> relatedLinks = await Task.Run(() => relatedLinkContributor.GetLinksAsync(relatedLinkRequest, contributorCancellationToken), cancellationToken)
            .WaitAsync(timeout, cancellationToken)
            .ConfigureAwait(false);
          return new ContributorAnswer(group, [.. relatedLinks.Where(IsSiteRelative)], null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
          throw;
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
          string seconds = timeout.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture);
          return new ContributorAnswer(group, [], $"{group} did not answer within {seconds} s.");
        }
        catch (Exception exception)
        {
          logger.LogWarning(exception, "The related-link contributor {Contributor} failed for {Key}.", relatedLinkContributor.GetType().FullName, relatedLinkRequest.Key);
          return new ContributorAnswer(group, [], $"{group} could not list its links: {exception.Message}");
        }
      }

      private static string GroupOf(IRelatedLinkContributor relatedLinkContributor)
      {
        string? group = relatedLinkContributor.Group;
        return string.IsNullOrWhiteSpace(group) ? relatedLinkContributor.GetType().Name : group;
      }

      private static bool IsSiteRelative(RelatedLink relatedLink) =>
        !string.IsNullOrWhiteSpace(relatedLink.Label)
        && relatedLink.Href is string href
        && href.StartsWith('/')
        && !href.StartsWith("//", StringComparison.Ordinal)
        && !href.Contains('\\', StringComparison.Ordinal);
    }

    private sealed record ContributorAnswer(string Group, ImmutableArray<RelatedLink> Links, string? Failure);
  }
}
