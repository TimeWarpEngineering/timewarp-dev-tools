#region Purpose
// Project-wide global usings for the repo explorer plugin.
#endregion

#region Design
// One list so individual files need no using directives.
#endregion

global using System.Collections.Immutable;
global using System.Diagnostics;
global using System.Globalization;
global using System.Text;
global using Microsoft.AspNetCore.Components.Web;
global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.MSBuild;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using TimeWarp.DevTools;
global using TimeWarp.DevTools.RepoExplorer;
global using TimeWarp.DevTools.RepoExplorer.Browsing;
global using TimeWarp.DevTools.RepoExplorer.Features.Explorer;
global using TimeWarp.DevTools.RepoExplorer.Loading;
global using TimeWarp.DevTools.RepoExplorer.Map;
global using TimeWarp.Mediator;
global using TimeWarp.State;
