#region Purpose
// Project-wide global usings for the State inspector plugin.
#endregion

#region Design
// One list so individual files need no using directives.
#endregion

global using System.Collections.Immutable;
global using System.Diagnostics.CodeAnalysis;
global using System.Globalization;
global using System.Reflection;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Cors.Infrastructure;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Http.Features;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.DependencyInjection.Extensions;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Options;
global using Microsoft.Net.Http.Headers;
global using TimeWarp.DevTools;
global using TimeWarp.DevTools.State;
global using TimeWarp.DevTools.State.Features.Inspector;
global using TimeWarp.Mediator;
global using TimeWarp.SourceGenerators;
global using TimeWarp.State;
global using TimeWarp.State.DevTools.Export;
