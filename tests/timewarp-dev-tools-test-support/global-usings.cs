#region Purpose
// Common imports for test support.
#endregion

#region Design
// Keep runfile imports independent from the shared project.
#endregion

global using AngleSharp.Dom;
global using Bunit;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Components;
global using Microsoft.AspNetCore.TestHost;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;
global using Microsoft.CodeAnalysis;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using System.Collections.Immutable;
global using System.Net.Sockets;
global using System.Net;
global using TimeWarp.Amuru;
global using TimeWarp.DevTools.RepoExplorer.Loading;
global using TimeWarp.DevTools.Shell;
global using TimeWarp.DevTools.State;
