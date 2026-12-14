# Many-diagrams fixture repository

A larger repository the Diagrams plugin tests read (task 015): 26 Ramani state machines and 10 class
models under `source/`, plus 6 state machines and 2 class models under `tests/`, so the sidebar list is
far taller than the browser and the Hide test models toggle has something to hide. Three projects
(`fleet-workflows` references `fleet-domain`; `fleet-workflows-tests` references `fleet-workflows`)
give the observed package diagram two edges. The paths are deep on purpose, to exercise the
one-line path truncation.

Like `sample-repository`, the projects reference no package: the plugin reads the models from C#
syntax and never compiles them. The `Directory.Build.props` and `Directory.Packages.props` stop MSBuild
from importing the timewarp-dev-tools repository's own props.
