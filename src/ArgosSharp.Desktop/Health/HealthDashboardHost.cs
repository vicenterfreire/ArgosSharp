using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArgosSharp.Desktop.Health;

public static class HealthDashboardHost
{
    /// <summary>
    /// Headless entrypoint invoked by App.xaml.cs when launched with --health-dashboard
    /// or --health-check-once. Returns process exit code.
    /// </summary>
    public static async Task<int> RunHeadlessAsync(string[] args, CancellationToken cancellationToken = default)
    {
        try
        {
            await RunAsync(args, cancellationToken);
            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    public static async Task RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        var port = GetIntArg(args, "--port") ?? 5088;
        var runOnce = args.Any(a => string.Equals(a, "--health-check-once", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(a, "--run-once", StringComparison.OrdinalIgnoreCase));
        var noBrowser = args.Any(a => string.Equals(a, "--no-browser", StringComparison.OrdinalIgnoreCase));
        var urlsArg = GetStringArg(args, "--urls");
        var urls = urlsArg ?? $"http://0.0.0.0:{port}";
        var displayUrl = urlsArg ?? $"http://localhost:{port}";
        var token = Environment.GetEnvironmentVariable("ARGOS_HEALTH_TOKEN");

        if (runOnce)
        {
            var hostBuilder = Host.CreateApplicationBuilder();
            RegisterDesktopCore(hostBuilder.Services, hostBuilder.Logging);
            using var host = hostBuilder.Build();
            await host.StartAsync(cancellationToken);
            var health = host.Services.GetRequiredService<IScraperHealthService>();
            var dashboard = await health.RunAsync(cancellationToken);
            Console.WriteLine(JsonSerializer.Serialize(dashboard, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
            await host.StopAsync(CancellationToken.None);
            return;
        }

        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls(urls);
        builder.Environment.ApplicationName = "ArgosSharp.HealthDashboard";

        // Reuse the same local composition as Desktop, but without WPF.
        RegisterDesktopCore(builder.Services, builder.Logging);

        var app = builder.Build();

        if (!string.IsNullOrWhiteSpace(token))
        {
            app.Use(async (ctx, next) =>
            {
                var provided = ctx.Request.Headers["X-Argos-Health-Token"].ToString();
                if (string.IsNullOrEmpty(provided) && ctx.Request.Query.TryGetValue("token", out var queryToken))
                    provided = queryToken.ToString();
                if (!string.Equals(provided, token, StringComparison.Ordinal))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await ctx.Response.WriteAsync("Unauthorized");
                    return;
                }
                await next();
            });
        }

        app.MapGet("/", async (IScraperHealthService health, CancellationToken ct) =>
        {
            var dashboard = await health.GetLatestAsync(ct);
            return Results.Content(RenderHtml(dashboard, displayUrl), "text/html; charset=utf-8");
        });

        app.MapGet("/api/health", async (IScraperHealthService health, CancellationToken ct) =>
        {
            var dashboard = await health.GetLatestAsync(ct);
            return Results.Json(dashboard);
        });

        app.MapPost("/api/health/run", async (IScraperHealthService health, CancellationToken ct) =>
        {
            var dashboard = await health.RunAsync(ct);
            return Results.Json(dashboard);
        });

        app.Lifetime.ApplicationStarted.Register(() =>
        {
            var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("HealthDashboard");
            logger.LogInformation("ArgosSharp health dashboard running at {Url}", displayUrl);
            Console.WriteLine($"ArgosSharp health dashboard: {displayUrl}");
            if (!noBrowser)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = displayUrl,
                        UseShellExecute = true
                    });
                }
                catch { /* ignore */ }
            }
        });

        // Run a first check on startup in background so dashboard has data.
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var health = scope.ServiceProvider.GetRequiredService<IScraperHealthService>();
                await health.RunAsync(CancellationToken.None);
            }
            catch { /* logged inside service */ }
        }, CancellationToken.None);

        await app.RunAsync(cancellationToken);
    }

    private static void RegisterDesktopCore(IServiceCollection services, ILoggingBuilder logging)
    {
        var paths = new ArgosSharp.Desktop.Configuration.LocalAppPaths();
        paths.EnsureDirectories();

        services.AddSingleton<ArgosSharp.Desktop.Configuration.ILocalAppPaths>(paths);
        services.AddHttpClient();

        var connectionString = $"Data Source={paths.DatabasePath}";
        ArgosSharp.Infrastructure.DependencyInjection.AddLocalInfrastructure(services, connectionString);
        ArgosSharp.Domain.DependencyInjection.AddDomain(services);
        ArgosSharp.Application.DependencyInjection.AddApplicationCore(services);

        services.RemoveAll<ArgosSharp.Application.Services.JobExecutionQueue.IJobExecutionQueue>();
        services.AddSingleton<ArgosSharp.Desktop.Workers.ILocalJobExecutionQueue, ArgosSharp.Desktop.Workers.LocalJobExecutionQueue>();
        services.AddSingleton<ArgosSharp.Application.Services.JobExecutionQueue.IJobExecutionQueue>(sp =>
            sp.GetRequiredService<ArgosSharp.Desktop.Workers.ILocalJobExecutionQueue>());

        services.AddSingleton<ArgosSharp.Desktop.Shared.IDesktopLocalizer, ArgosSharp.Desktop.Services.DesktopLocalizer>();
        services.AddSingleton<ArgosSharp.Desktop.Shared.IDesktopFacade, ArgosSharp.Desktop.Services.DesktopFacade>();
        services.AddSingleton<IScraperHealthService, ScraperHealthService>();

        services.AddHostedService<ArgosSharp.Desktop.Configuration.LocalBootstrapper>();
        // No LocalJobWorker in dashboard mode: this process is only for health checks.

        logging.AddProvider(new ArgosSharp.Desktop.Logging.FileLoggerProvider(paths.LogsDirectory));
    }

    private static int? GetIntArg(string[] args, string name)
        => int.TryParse(GetStringArg(args, name), out var value) ? value : null;

    private static string? GetStringArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        }
        return null;
    }

    public static string RenderHtml(ScraperHealthDashboard dashboard, string baseUrl)
    {
        var sb = new StringBuilder();
        sb.Append("""
<!doctype html>
<html lang="pt-BR">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>ArgosSharp - Saúde dos Scrapers</title>
  <style>
    :root { --bg:#f6f7fb; --card:#fff; --muted:#6b7280; --text:#111827; --line:#e5e7eb; }
    * { box-sizing: border-box; }
    body { margin:0; font-family: Inter, Segoe UI, Arial, sans-serif; background:var(--bg); color:var(--text); }
    .wrap { max-width: 1100px; margin: 0 auto; padding: 24px 16px 40px; }
    header { display:flex; gap:16px; align-items:flex-start; justify-content:space-between; flex-wrap:wrap; margin-bottom: 20px; }
    h1 { margin:0; font-size: 28px; }
    .sub { color:var(--muted); margin-top:6px; }
    .actions { display:flex; gap:10px; align-items:center; }
    button { background:#111827; color:#fff; border:0; padding:10px 14px; border-radius:10px; cursor:pointer; font-weight:600; }
    button:hover { opacity:.9; }
    .meta { color:var(--muted); font-size: 14px; }
    .grid { display:grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 16px; }
    .card { background:var(--card); border:1px solid var(--line); border-radius:14px; padding:16px 16px 14px 18px; box-shadow: 0 1px 2px rgba(0,0,0,.04); border-left: 8px solid #9ca3af; min-width:0; }
    .card-top { display:flex; align-items:center; justify-content:space-between; gap:10px; margin-bottom:10px; }
    .source { font-size: 18px; font-weight: 700; word-break: break-word; }
    .badge { padding:4px 10px; border-radius:999px; font-size:12px; font-weight:700; white-space:nowrap; }
    .row { display:flex; justify-content:space-between; gap:12px; padding:6px 0; border-top:1px dashed #edf0f3; font-size:14px; }
    .row:first-of-type { border-top:0; }
    .k { color:var(--muted); }
    .v { font-weight:600; text-align:right; word-break: break-word; }
    .reason { margin-top:10px; font-size:13px; color:#374151; background:#f9fafb; border-radius:8px; padding:8px 10px; }
    .empty { padding:28px; background:var(--card); border:1px dashed var(--line); border-radius:14px; color:var(--muted); }
    footer { margin-top:22px; color:var(--muted); font-size:13px; }
    code { background:#f3f4f6; padding:2px 6px; border-radius:6px; }
  </style>
</head>
<body>
  <div class="wrap">
    <header>
      <div>
        <h1>Saúde dos scrapers</h1>
        <div class="sub">Checagem da estrutura dos portais. "Sem notícias" para um termo não é erro.</div>
      </div>
      <div class="actions">
        <div class="meta" id="lastRun"></div>
        <button id="runBtn" onclick="runCheck()">Rodar checagem</button>
      </div>
    </header>
    <div id="grid" class="grid"></div>
    <footer>Dashboard local ArgosSharp. API: <code>/api/health</code> · Rodar: <code>/api/health/run</code></footer>
  </div>
<script>
const BASE = '';
const TOKEN = new URLSearchParams(location.search).get('token') || '';
function apiUrl(path){ return BASE + path + (TOKEN ? (path.includes('?') ? '&' : '?') + 'token=' + encodeURIComponent(TOKEN) : ''); }
function fmtDate(v){ if(!v) return '—'; const d=new Date(v); return d.toLocaleString('pt-BR'); }
function esc(s){ return (s??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;'); }
function colors(status){
  switch(status){
    case 'Ok': return {border:'#22c55e', bg:'#f0fdf4', badge:'#dcfce7', text:'#166534', label:'OK'};
    case 'SemNoticias': return {border:'#3b82f6', bg:'#eff6ff', badge:'#dbeafe', text:'#1d4ed8', label:'Sem notícias'};
    case 'Atencao': return {border:'#f59e0b', bg:'#fffbeb', badge:'#fef3c7', text:'#92400e', label:'Atenção'};
    case 'Quebrado': return {border:'#ef4444', bg:'#fef2f2', badge:'#fee2e2', text:'#991b1b', label:'Quebrado'};
    default: return {border:'#9ca3af', bg:'#f9fafb', badge:'#f3f4f6', text:'#374151', label:status||'Desconhecido'};
  }
}
function render(d){
  document.getElementById('lastRun').textContent = 'Última execução: ' + fmtDate(d.lastRunAtUtc || d.generatedAtUtc);
  const grid = document.getElementById('grid');
  const items = d.sources || [];
  if(!items.length){ grid.innerHTML = '<div class="empty">Nenhum relatório ainda. Clique em <b>Rodar checagem</b>.</div>'; return; }
  grid.innerHTML = items.map(s => {
    const c = colors(s.status);
    const label = s.statusLabel || c.label;
    const reason = s.reason ? `<div class="reason">${esc(s.reason)}</div>` : '';
    const count = (s.itemCount ?? '—');
    const http = s.structureCheck?.httpStatusCode ?? '—';
    const search = s.searchCheck?.success ? `OK (${s.searchCheck.articlesMapped ?? s.searchCheck.itemsFound} itens)` : (s.searchCheck ? (s.searchCheck.message || 'sem resultado') : '—');
    return `
      <article class="card" style="border-left-color:${c.border}; background:linear-gradient(180deg, ${c.bg} 0%, #fff 28%);">
        <div class="card-top">
          <div class="source">${esc(s.source)}</div>
          <span class="badge" style="background:${c.badge}; color:${c.text};">${esc(label)}</span>
        </div>
        <div class="row"><span class="k">Última checagem</span><span class="v">${fmtDate(s.checkedAtUtc)}</span></div>
        <div class="row"><span class="k">Itens (estrutura)</span><span class="v">${esc(String(count))}</span></div>
        <div class="row"><span class="k">HTTP estrutura</span><span class="v">${esc(String(http))}</span></div>
        <div class="row"><span class="k">Busca teste</span><span class="v">${esc(String(search))}</span></div>
        ${reason}
      </article>`;
  }).join('');
}
async function load(){
  try { const r = await fetch(apiUrl('/api/health')); render(await r.json()); }
  catch(e){ document.getElementById('grid').innerHTML = '<div class="empty">Falha ao carregar: '+esc(String(e))+'</div>'; }
}
async function runCheck(){
  const btn = document.getElementById('runBtn');
  btn.disabled = true; btn.textContent = 'Rodando...';
  try {
    const r = await fetch(apiUrl('/api/health/run'), {method:'POST'});
    render(await r.json());
  } catch(e) { alert('Falha ao rodar checagem: ' + e); }
  finally { btn.disabled = false; btn.textContent = 'Rodar checagem'; }
}
load();
setInterval(load, 30000);
</script>
</body>
</html>
""");
        // embed initial state to avoid empty flash
        var json = JsonSerializer.Serialize(dashboard, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        sb.Replace("load();", $"render({json});\nload();");
        return sb.ToString();
    }
}
