# Repo explorer fixture repository

A small repository the repo explorer tests load (task 003). It has a root `.slnx`, two projects,
slices under `Sample.Features`, three `[ApiRoute]` routes, and two Mediator-style handlers in a
second project. `DeleteTodo` has no handler on purpose.

The `Directory.Build.props` and `Directory.Packages.props` here stop MSBuild from importing the
timewarp-dev-tools repository's own props. The projects reference no package.
