#region Purpose
// Project-wide global usings for the diagrams plugin.
#endregion

#region Design
// One list so individual files need no using directives.
#endregion

global using System.Collections.Immutable;
global using System.Diagnostics;
global using System.Globalization;
global using System.Text;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using TimeWarp.DevTools;
global using TimeWarp.DevTools.Diagrams;
global using TimeWarp.DevTools.Diagrams.Catalog;
global using TimeWarp.DevTools.Diagrams.Features.Diagrams;
global using TimeWarp.DevTools.Diagrams.Reading;
global using TimeWarp.DevTools.Diagrams.Reading.ClassModels;
global using TimeWarp.DevTools.Diagrams.Reading.StateMachines;
global using TimeWarp.DevTools.RepoExplorer.Browsing;
global using TimeWarp.DevTools.RepoExplorer.Loading;
global using TimeWarp.Mediator;
global using TimeWarp.Muundo;
global using TimeWarp.Muundo.Pele;
global using TimeWarp.Pele;
global using TimeWarp.Pele.Diagrams.State;
global using TimeWarp.Ramani.Classes;
global using TimeWarp.Ramani.Classes.Pele;
global using TimeWarp.State;
