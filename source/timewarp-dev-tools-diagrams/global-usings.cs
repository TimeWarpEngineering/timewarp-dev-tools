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
global using TimeWarp.DevTools.RepoExplorer;
global using TimeWarp.DevTools.RepoExplorer.Browsing;
global using TimeWarp.DevTools.RepoExplorer.Loading;
global using TimeWarp.DevTools.RepoExplorer.Map;
global using TimeWarp.Mediator;
global using TimeWarp.State;
