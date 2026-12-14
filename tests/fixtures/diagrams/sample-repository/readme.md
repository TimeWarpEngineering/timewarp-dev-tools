# Diagrams fixture repository

A small repository the Diagrams plugin tests read (task 014). It has a root `.slnx`, two projects
(`door-model` references `door-contracts`, so the observed package diagram has one edge), one Ramani
state machine (`door`, in `source/door-model/door-machine.cs`) and one Ramani class model (`door-parts`,
in `source/door-model/door-class-model.cs`).

The projects reference no package: the Diagrams plugin reads the models from C# syntax and never
compiles them, so `Machine` and `ClassModel` are not resolved here. The `Directory.Build.props` and
`Directory.Packages.props` stop MSBuild from importing the timewarp-dev-tools repository's own props.
The browser test copies this folder to a temporary directory before it edits a model file.
