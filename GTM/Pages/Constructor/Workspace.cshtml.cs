using System.Globalization;
using System.Text.Json;
using GTM.Data;
using GTM.Models;
using GTM.Options;
using GTM.Services;
using GTM.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GTM.Pages.Constructor
{
    public class WorkspaceModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IRetrospectiveAnalysisService _analysis;
        private readonly IPlastHistoryService _plasts;
        private readonly ReportExportService _reports;
        private readonly ICurrentUser _user;
        private readonly IDataQualityService _quality;
        private readonly IGtmCandidateService _candidates;
        private readonly IInjectionAnalyticsService _injection;
        private readonly IPvtService _pvt;
        private readonly FieldReportBuilder _fieldReports;
        private readonly AnalysisOptions _options;

        public WorkspaceModel(
            AppDbContext db,
            IRetrospectiveAnalysisService analysis,
            IPlastHistoryService plasts,
            ReportExportService reports,
            ICurrentUser user,
            IDataQualityService quality,
            IGtmCandidateService candidates,
            IInjectionAnalyticsService injection,
            IPvtService pvt,
            FieldReportBuilder fieldReports,
            IOptions<AnalysisOptions> options)
        {
            _db = db;
            _analysis = analysis;
            _plasts = plasts;
            _reports = reports;
            _user = user;
            _quality = quality;
            _candidates = candidates;
            _injection = injection;
            _pvt = pvt;
            _fieldReports = fieldReports;
            _options = options.Value;
        }

        public ConstructorJob Job { get; private set; } = new();
        public string Step { get; private set; } = "data";
        public string Mode { get; private set; } = "table";

        [BindProperty(SupportsGet = true)]
        public string Target { get; set; } = "well";

        [BindProperty(SupportsGet = true)]
        public string? WellId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? PlastId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string Parameter { get; set; } = "OilRate";

        [BindProperty(SupportsGet = true)]
        public DateTime? PeriodFrom { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? PeriodTo { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool Run { get; set; }

        [BindProperty(SupportsGet = true)]
        public bool ForecastRun { get; set; }

        [BindProperty(SupportsGet = true)]
        public string[] Method { get; set; } = Array.Empty<string>();

        [BindProperty(SupportsGet = true)]
        public int Horizon { get; set; } = 30;

        [BindProperty(SupportsGet = true)]
        public int MaWindow { get; set; } = 3;

        [BindProperty(SupportsGet = true)]
        public int? ReportId { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? RunId { get; set; }

        public List<FieldReport> SavedReports { get; private set; } = new();
        public FieldReport? OpenReport { get; private set; }
        public ReportBulletin? Bulletin { get; private set; }
        public InterventionEffectSection? InterventionEffect { get; private set; }

        [BindProperty]
        public ReportSettingsInput ReportInput { get; set; } = new();

        /// <summary>Учитывать планы мероприятий в прогнозе дебита нефти.</summary>
        [BindProperty(SupportsGet = true)]
        public bool IncludePlans { get; set; }

        /// <summary>Пакетный расчёт по всем скважинам/пластам.</summary>
        [BindProperty(SupportsGet = true)]
        public bool RunAll { get; set; }

        public List<Well> Network { get; private set; } = new();

        public IEnumerable<Well> ReportWellChoices => Network.Where(well =>
        {
            var type = (well.WellType ?? string.Empty).ToUpperInvariant();
            if (type is "UKPG" or "GTM" or "GCP" or "DKS" or "GPZ" or "SRG")
                return false;
            return !type.Contains("INJ");
        });
        public List<Well> ProductionWells { get; private set; } = new();
        public List<Plast> Plasts { get; private set; } = new();
        public IReadOnlyList<PlastMeasurement> PlastMeasurements { get; private set; } = Array.Empty<PlastMeasurement>();
        public IReadOnlyList<WellOption> WellOptions { get; private set; } = Array.Empty<WellOption>();
        public IReadOnlyList<WellOption> PlastOptions { get; private set; } = Array.Empty<WellOption>();
        public RetrospectiveAnalysisResult? Result { get; private set; }
        public RetrospectiveAnalysisResult? PlastResult { get; private set; }
        public ForecastBundle? ForecastResult { get; private set; }
        public Dictionary<string, ForecastBundle> ForecastByParameter { get; private set; } = new();
        public Dictionary<string, ForecastBundle> PlastForecastByParameter { get; private set; } = new();
        public PlastLifeEstimate? PlastLife { get; private set; }
        public Plast? SelectedPlast { get; private set; }
        public ReportInsightDocument? Insights { get; private set; }
        public string? ChartJson { get; private set; }
        public string? ParameterChartJson { get; private set; }
        public string? ForecastJson { get; private set; }
        public string? ReportChartJson { get; private set; }
        public string MapJson { get; private set; } = "[]";
        public ParameterDefinition SelectedParameter { get; private set; } = MeasurementParameters.All[0];
        public IReadOnlyList<ParameterDefinition> ActiveParameters { get; private set; } = MeasurementParameters.All;
        public DateTime? DataFrom { get; private set; }
        public DateTime? DataTo { get; private set; }
        public DataQualityReport? QualityReport { get; private set; }
        public IReadOnlyList<GtmCandidate> Candidates { get; private set; } = Array.Empty<GtmCandidate>();
        public InjectionAnalytics? Injection { get; private set; }
        public string PvtStatus { get; private set; } = "PVT не загружен";
        public double AnomalyThresholdPercent =>
            Settings.AnomalyPercent > 0 ? Settings.AnomalyPercent : _options.AnomalyThresholdPercent;

        public AnalysisSettings Settings { get; private set; } = new();
        public string RetroMethod { get; private set; } = RetroMethods.Linear;
        public string? FlowSummary { get; private set; }
        private double _terminalDecline = 0.08;
        public AnalysisOptions Units => _options;
        public AnalysisRun? CurrentRun { get; private set; }
        public List<BatchCalcRow> BatchRows { get; private set; } = new();
        public string? AppliedPlansNotice { get; private set; }
        public int AppliedPlansCount { get; private set; }
        public bool IsPlastTarget => string.Equals(Target, "plast", StringComparison.OrdinalIgnoreCase);
        private int ModelId => Job.ModelId;

        public async Task<IActionResult> OnGetAsync(int id, string? step, string? mode, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs
                .AsNoTracking()
                .Include(item => item.Model)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

            if (job == null)
                return NotFound();

            Job = job;
            Step = string.IsNullOrWhiteSpace(step) ? "data" : step.ToLowerInvariant();
            if (!Request.Query.ContainsKey("IncludePlans"))
                IncludePlans = true;
            Mode = string.IsNullOrWhiteSpace(mode) ? DefaultMode(Step) : mode.ToLowerInvariant();
            Target = IsPlastTarget ? "plast" : "well";
            Horizon = Horizon <= 0 ? _options.DefaultHorizonDays : Horizon;
            MaWindow = MaWindow < 2 ? _options.DefaultMaWindow : MaWindow;
            ActiveParameters = IsPlastTarget ? PlastParameters.All : MeasurementParameters.All;
            SelectedParameter = IsPlastTarget
                ? PlastParameters.Resolve(Parameter)
                : MeasurementParameters.Resolve(Parameter);
            Parameter = SelectedParameter.Key;
            ApplySettings();
            if (Settings.ParameterKeys.Count > 0)
            {
                var filtered = ActiveParameters.Where(item => Settings.ParameterKeys.Contains(item.Key)).ToList();
                if (filtered.Count > 0)
                {
                    ActiveParameters = filtered;
                    if (filtered.All(item => item.Key != Parameter))
                    {
                        SelectedParameter = filtered[0];
                        Parameter = SelectedParameter.Key;
                    }
                }
            }

            Network = await _db.Wells
                .AsNoTracking()
                .Include(well => well.Measurements)
                .Where(well => well.ModelId == ModelId)
                .OrderBy(well => well.Id)
                .ToListAsync(cancellationToken);

            MapJson = JsonSerializer.Serialize(Network.Select(well => new
            {
                id = well.Id,
                name = well.Name,
                wellType = well.WellType,
                status = well.Status,
                plastId = well.PlastId,
                coordinateX = well.CoordinateX,
                coordinateY = well.CoordinateY
            }));
            ProductionWells = Network
                .Where(well => well.WellType == "WELL" || well.WellType == "Oil" || well.WellType == "Gas")
                .ToList();
            await _plasts.EnsureHistoryAsync(ModelId, cancellationToken);
            Plasts = await _db.Plasts.AsNoTracking().Where(plast => plast.ModelId == ModelId).OrderBy(plast => plast.Id).ToListAsync(cancellationToken);
            WellOptions = await _analysis.GetWellsAsync(ModelId, cancellationToken);
            PlastOptions = await _plasts.GetPlastOptionsAsync(ModelId, cancellationToken);

            if (string.IsNullOrWhiteSpace(WellId))
                WellId = WellOptions.FirstOrDefault()?.Id;
            if (string.IsNullOrWhiteSpace(PlastId))
                PlastId = PlastOptions.FirstOrDefault()?.Id;

            if (!string.IsNullOrWhiteSpace(PlastId))
                SelectedPlast = await _plasts.GetPlastAsync(ModelId, PlastId, cancellationToken);

            if (Step == "data" && Mode == "plast")
                PlastMeasurements = await _plasts.GetMeasurementsAsync(ModelId, PlastId, cancellationToken);

            PvtStatus = _pvt.StatusLabel(await _pvt.GetAsync(ModelId, cancellationToken));
            if (Step == "data")
            {
                if (Mode is "quality" or "table")
                    QualityReport = await _quality.AnalyzeModelAsync(ModelId, cancellationToken);
                if (Mode == "candidates")
                    Candidates = await _candidates.RankAsync(ModelId, cancellationToken);
                if (Mode == "injection")
                    Injection = await _injection.AnalyzeAsync(ModelId, cancellationToken);
            }

            if (IsPlastTarget && !string.IsNullOrWhiteSpace(PlastId))
            {
                var span = await _plasts.GetSpanAsync(ModelId, PlastId, cancellationToken);
                DataFrom = span.From;
                DataTo = span.To;
            }
            else if (!string.IsNullOrWhiteSpace(WellId))
            {
                var span = await _analysis.GetMeasurementSpanAsync(ModelId, WellId, cancellationToken);
                DataFrom = span.From;
                DataTo = span.To;
            }

            var requestedFrom = ReadQueryDate("PeriodFrom");
            var requestedTo = ReadQueryDate("PeriodTo");
            if (requestedFrom.HasValue)
                PeriodFrom = requestedFrom;
            else
            {
                var end = requestedTo ?? DataTo ?? Job.AsOfDate.Date;
                var start = end.AddDays(-(RetrospectiveCalculator.WindowDays - 1));
                if (DataFrom.HasValue && DataFrom.Value.Date > start)
                    start = DataFrom.Value.Date;
                PeriodFrom = start;
            }

            if (requestedTo.HasValue)
                PeriodTo = requestedTo;
            else
                PeriodTo = DataTo ?? Job.AsOfDate.Date;

            if (Step == "report")
            {
                await LoadReportCatalogAsync(cancellationToken);
                if (string.Equals(Mode, "create", StringComparison.OrdinalIgnoreCase))
                    PrepareReportDefaults();
                else if (ReportId.HasValue)
                    await OpenSavedReportAsync(cancellationToken);
            }
            else if (Step is "retro" or "forecast")
            {
                if (RunAll && (Run || ForecastRun || RunId.HasValue))
                {
                    await EnsureWorkspaceContextAsync(cancellationToken);
                    if (RunId.HasValue)
                        await TryLoadSavedRunAsync(RunId.Value, cancellationToken);
                    if (BatchRows.Count == 0)
                        await LoadBatchAsync(Step == "forecast", cancellationToken);
                }
                else if (RunId.HasValue)
                    await TryLoadSavedRunAsync(RunId.Value, cancellationToken);
                else if (Step == "report" || Run || ForecastRun)
                    await LoadAnalysisAsync(cancellationToken);
                else
                    await TryLoadLatestRunAsync(Step == "forecast" ? AnalysisRunKinds.Forecast : AnalysisRunKinds.Retro, cancellationToken);
            }

            return Page();
        }

        public async Task<IActionResult> OnPostRunRetroAsync(int id, CancellationToken cancellationToken)
        {
            if (!await BindJobAsync(id, cancellationToken))
                return NotFound();
            Step = "retro";
            Mode = RunAll ? "batch" : (string.IsNullOrWhiteSpace(Mode) ? "calc" : Mode);
            Run = true;
            await EnsureWorkspaceContextAsync(cancellationToken);
            if (RunAll)
            {
                await LoadBatchAsync(forecast: false, cancellationToken);
                var runId = await SaveRunAsync(AnalysisRunKinds.Retro, cancellationToken);
                return Redirect($"/constructor/{id}/retro?mode=batch&Target={Target}&RunAll=true&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&RunId={runId}");
            }

            await LoadAnalysisAsync(cancellationToken);
            var singleRunId = await SaveRunAsync(AnalysisRunKinds.Retro, cancellationToken);
            return Redirect($"/constructor/{id}/retro?mode={Mode}&Target={Target}&WellId={Uri.EscapeDataString(WellId ?? "")}&PlastId={Uri.EscapeDataString(PlastId ?? "")}&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&RunId={singleRunId}");
        }

        public async Task<IActionResult> OnPostRunForecastAsync(int id, CancellationToken cancellationToken)
        {
            if (!await BindJobAsync(id, cancellationToken))
                return NotFound();
            Step = "forecast";
            Mode = RunAll ? "batch" : (string.IsNullOrWhiteSpace(Mode) ? "chart" : Mode);
            ForecastRun = true;
            Run = true;
            await EnsureWorkspaceContextAsync(cancellationToken);
            var methods = string.Join("&", SelectedMethodKeys().Select(key => "Method=" + key));
            var plansQs = "&IncludePlans=" + (IncludePlans ? "true" : "false");
            if (RunAll)
            {
                await LoadBatchAsync(forecast: true, cancellationToken);
                var runId = await SaveRunAsync(AnalysisRunKinds.Forecast, cancellationToken);
                return Redirect($"/constructor/{id}/forecast?mode=batch&Target={Target}&RunAll=true&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&Horizon={Horizon}&MaWindow={MaWindow}&{methods}{plansQs}&RunId={runId}");
            }

            await LoadAnalysisAsync(cancellationToken);
            var singleRunId = await SaveRunAsync(AnalysisRunKinds.Forecast, cancellationToken);
            return Redirect($"/constructor/{id}/forecast?mode={Mode}&Target={Target}&WellId={Uri.EscapeDataString(WellId ?? "")}&PlastId={Uri.EscapeDataString(PlastId ?? "")}&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&Horizon={Horizon}&MaWindow={MaWindow}&{methods}{plansQs}&RunId={singleRunId}");
        }

        public async Task<IActionResult> OnPostApplyQualityAsync(int id, CancellationToken cancellationToken)
        {
            if (!await BindJobAsync(id, cancellationToken))
                return NotFound();
            await _quality.ApplyFlagsAsync(Job.ModelId, cancellationToken);
            return Redirect($"/constructor/{id}/data?mode=quality");
        }

        public async Task<IActionResult> OnPostCreateReportAsync(int id, CancellationToken cancellationToken)
        {
            if (!await BindJobAsync(id, cancellationToken))
                return NotFound();
            foreach (var key in ModelState.Keys.Where(item => !item.StartsWith("ReportInput", StringComparison.Ordinal)).ToList())
                ModelState.Remove(key);
            Step = "report";
            Mode = "create";
            if (ReportInput.Scope == ReportScopes.Well && string.IsNullOrWhiteSpace(ReportInput.WellId))
                ModelState.AddModelError("ReportInput.WellId", "Выберите скважину");
            if (ReportInput.Scope == ReportScopes.Plast && string.IsNullOrWhiteSpace(ReportInput.PlastId))
                ModelState.AddModelError("ReportInput.PlastId", "Выберите пласт");
            if (ReportInput.PeriodTo.Date < ReportInput.PeriodFrom.Date)
                ModelState.AddModelError("ReportInput.PeriodTo", "Конец периода раньше начала");
            if (!ModelState.IsValid)
            {
                var text = string.Join("; ", ModelState
                    .SelectMany(pair => pair.Value!.Errors.Select(error =>
                        pair.Key + ": " + (string.IsNullOrWhiteSpace(error.ErrorMessage) ? error.Exception?.Message : error.ErrorMessage)))
                    .Where(line => !string.IsNullOrWhiteSpace(line)));
                if (!string.IsNullOrWhiteSpace(text))
                    ModelState.AddModelError(string.Empty, text);
            }

            await EnsureWorkspaceContextAsync(cancellationToken);
            if (!ModelState.IsValid)
            {
                await LoadReportCatalogAsync(cancellationToken);
                return Page();
            }

            var entity = new FieldReport
            {
                JobId = Job.Id,
                Name = ReportInput.Name.Trim(),
                Scope = ReportInput.Scope is ReportScopes.Well or ReportScopes.Plast ? ReportInput.Scope : ReportScopes.All,
                WellId = ReportInput.Scope == ReportScopes.Well ? ReportInput.WellId : null,
                PlastId = ReportInput.Scope == ReportScopes.Plast ? ReportInput.PlastId : null,
                PeriodFrom = DateTime.SpecifyKind(ReportInput.PeriodFrom.Date, DateTimeKind.Utc),
                PeriodTo = DateTime.SpecifyKind(ReportInput.PeriodTo.Date, DateTimeKind.Utc),
                HorizonDays = Math.Clamp(ReportInput.HorizonDays, 1, 365),
                IncludeForecast = ReportInput.IncludeForecast,
                IncludePlans = ReportInput.IncludePlans,
                IncludeQuality = ReportInput.IncludeQuality,
                IncludeEconomics = ReportInput.IncludeEconomics,
                TopCount = Math.Clamp(ReportInput.TopCount, 3, 30),
                CreatedBy = _user.IsAuthenticated ? _user.DisplayName : "Администратор",
                CreatedAt = DateTime.UtcNow
            };
            entity.BodyJson = JsonSerializer.Serialize(await _fieldReports.BuildAsync(entity, Job.ModelId, cancellationToken));
            _db.FieldReports.Add(entity);
            await _db.SaveChangesAsync(cancellationToken);
            return Redirect($"/constructor/{id}/report?reportId={entity.Id}");
        }

        public async Task<IActionResult> OnPostDeleteReportAsync(int id, int reportId, CancellationToken cancellationToken)
        {
            if (!await BindJobAsync(id, cancellationToken))
                return NotFound();
            var item = await _db.FieldReports.FirstOrDefaultAsync(report => report.Id == reportId && report.JobId == Job.Id, cancellationToken);
            if (item != null)
            {
                _db.FieldReports.Remove(item);
                await _db.SaveChangesAsync(cancellationToken);
            }

            return Redirect($"/constructor/{id}/report");
        }

        private async Task LoadReportCatalogAsync(CancellationToken cancellationToken)
        {
            SavedReports = await _db.FieldReports.AsNoTracking()
                .Where(report => report.JobId == Job.Id)
                .OrderByDescending(report => report.CreatedAt)
                .ToListAsync(cancellationToken);
        }

        private void PrepareReportDefaults()
        {
            if (!string.IsNullOrWhiteSpace(ReportInput.Name))
                return;
            var end = (PeriodTo ?? Job.AsOfDate).Date;
            ReportInput.PeriodTo = end;
            ReportInput.PeriodFrom = (PeriodFrom ?? end.AddDays(-89)).Date;
            ReportInput.HorizonDays = Horizon > 0 ? Horizon : 30;
            ReportInput.Scope = ReportScopes.Well;
            ReportInput.WellId = WellId;
            ReportInput.PlastId = PlastId;
            ReportInput.IncludeForecast = true;
            ReportInput.IncludePlans = true;
            ReportInput.IncludeQuality = true;
            ReportInput.IncludeEconomics = true;
            ReportInput.TopCount = 10;
            ReportInput.Name = $"Отчёт {end:dd.MM.yyyy}";
        }

        private async Task OpenSavedReportAsync(CancellationToken cancellationToken)
        {
            OpenReport = await _db.FieldReports.AsNoTracking()
                .FirstOrDefaultAsync(report => report.Id == ReportId && report.JobId == Job.Id, cancellationToken);
            if (OpenReport == null)
                return;
            Bulletin = JsonSerializer.Deserialize<ReportBulletin>(OpenReport.BodyJson) ?? new ReportBulletin();
            PeriodFrom = OpenReport.PeriodFrom;
            PeriodTo = OpenReport.PeriodTo;
            Horizon = OpenReport.HorizonDays;
            IncludePlans = OpenReport.IncludePlans;
            await LoadInterventionEffectAsync(cancellationToken);
            if (OpenReport.Scope != ReportScopes.Well)
                return;
            Target = "well";
            WellId = OpenReport.WellId;
            PlastId = OpenReport.PlastId;
            ForecastRun = OpenReport.IncludeForecast;
            await LoadAnalysisAsync(cancellationToken);
        }

        private async Task LoadInterventionEffectAsync(CancellationToken cancellationToken)
        {
            if (OpenReport == null)
                return;
            var modelItems = await _db.GtmInterventions.AsNoTracking()
                .Where(item => item.ModelId == Job.ModelId && item.Status != GtmInterventionStatuses.Cancelled)
                .OrderBy(item => item.PlannedDate)
                .ToListAsync(cancellationToken);
            if (modelItems.Count == 0)
                return;

            var plastNames = Plasts.ToDictionary(
                plast => plast.Id,
                plast => string.IsNullOrWhiteSpace(plast.Name) ? plast.Id : plast.Name,
                StringComparer.OrdinalIgnoreCase);
            var wellNames = Network.ToDictionary(
                well => well.Id,
                well => string.IsNullOrWhiteSpace(well.Name) ? well.Id : well.Name,
                StringComparer.OrdinalIgnoreCase);
            var scopeIds = OpenReport.Scope switch
            {
                ReportScopes.Well => new HashSet<string>(StringComparer.OrdinalIgnoreCase) { OpenReport.WellId ?? "" },
                ReportScopes.Plast => Network.Where(well => string.Equals(well.PlastId, OpenReport.PlastId, StringComparison.OrdinalIgnoreCase)).Select(well => well.Id).ToHashSet(StringComparer.OrdinalIgnoreCase),
                _ => null
            };
            var shown = modelItems.Where(item => scopeIds == null
                || (item.WellId != null && scopeIds.Contains(item.WellId))
                || (OpenReport.Scope == ReportScopes.Plast && string.Equals(item.PlastId, OpenReport.PlastId, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var wellId = OpenReport.Scope == ReportScopes.Well ? OpenReport.WellId : null;
            var showCharts = !string.IsNullOrWhiteSpace(wellId);
            var parameter = "OilRate";
            var title = "Дебит нефти";
            var unit = "т/сут";
            if (showCharts)
            {
                var well = Network.FirstOrDefault(item => string.Equals(item.Id, wellId, StringComparison.OrdinalIgnoreCase));
                var tail = well?.Measurements.OrderByDescending(item => item.Date).Take(7).ToList() ?? new List<Measurement>();
                if (tail.Count > 0 && tail.Average(item => item.GasRate) >= 20 && tail.Average(item => item.OilRate) < 12)
                {
                    parameter = "GasRate";
                    title = "Дебит газа";
                    unit = "тыс. м³/сут";
                }
            }

            SavedRateForecast? without = null;
            SavedRateForecast? with = null;
            if (showCharts)
            {
                var runs = await _db.AnalysisRuns.AsNoTracking()
                    .Where(run => run.JobId == Job.Id
                                  && run.Kind == AnalysisRunKinds.Forecast
                                  && run.WellId == wellId)
                    .OrderByDescending(run => run.CreatedAt)
                    .Select(run => new { run.ResultJson, run.CreatedAt })
                    .Take(40)
                    .ToListAsync(cancellationToken);
                foreach (var run in runs)
                {
                    var flag = SavedForecastReader.ReadIncludePlans(run.ResultJson);
                    if (flag != true && without == null)
                        without = SavedForecastReader.Read(run.ResultJson, parameter, run.CreatedAt);
                    if (flag == true && with == null)
                        with = SavedForecastReader.Read(run.ResultJson, parameter, run.CreatedAt);
                    if (without is { Found: true } && with is { Found: true })
                        break;
                }
            }

            var encodedWell = Uri.EscapeDataString(wellId ?? "");
            InterventionEffect = new InterventionEffectSection
            {
                Items = shown.Select(item => new InterventionEffectRow
                {
                    When = (item.CompletedDate ?? item.PlannedDate).ToString("dd.MM.yyyy"),
                    Type = GtmInterventionTypes.TitleWithExpand(item.Type),
                    Well = item.WellId != null && wellNames.TryGetValue(item.WellId, out var wellName) ? wellName : item.WellId ?? "—",
                    Plast = item.PlastId != null && plastNames.TryGetValue(item.PlastId, out var plastName) ? plastName : item.PlastId ?? "—",
                    Status = item.Status switch
                    {
                        GtmInterventionStatuses.Done => "Выполнено",
                        GtmInterventionStatuses.InProgress => "В работе",
                        GtmInterventionStatuses.Planned => "Запланировано",
                        _ => item.Status
                    },
                    Gain = (item.ActualOilGain ?? item.ExpectedOilGain).ToString("0.0")
                }).ToList(),
                ShowCharts = showCharts,
                ParameterTitle = title,
                Unit = unit,
                WithoutPlans = without is { Found: true } ? without : null,
                WithPlans = with is { Found: true } ? with : null,
                MissingMessage = showCharts && without is not { Found: true }
                    ? "Выполните прогноз скважины без учёта мероприятий."
                    : null,
                ForecastUrl = $"/constructor/{Job.Id}/forecast?Target=well&WellId={encodedWell}&IncludePlans=false",
                WithPlansUrl = $"/constructor/{Job.Id}/forecast?Target=well&WellId={encodedWell}&IncludePlans=true"
            };
        }

        public bool IsMethodSelected(string key)
        {
            if (Method == null || Method.Length == 0)
                return key is ForecastMethods.ArpsModified or ForecastMethods.ArpsHyp or ForecastMethods.Arps;

            return Method.Any(item =>
                string.Equals(ForecastMethods.Normalize(item), ForecastMethods.Normalize(key), StringComparison.OrdinalIgnoreCase));
        }

        public string StepLink(string step)
        {
            var parts = new List<string>
            {
                "Target=" + Target,
                "WellId=" + Uri.EscapeDataString(WellId ?? string.Empty),
                "PlastId=" + Uri.EscapeDataString(PlastId ?? string.Empty),
                "PeriodFrom=" + PeriodFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "PeriodTo=" + PeriodTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "Horizon=" + Horizon,
                "MaWindow=" + MaWindow,
                "Parameter=" + Parameter
            };
            if (Run)
                parts.Add("Run=true");
            if (ForecastRun)
                parts.Add("ForecastRun=true");
            parts.AddRange(SelectedMethodKeys().Select(key => "Method=" + key));
            return $"/constructor/{Job.Id}/{step}?" + string.Join("&", parts);
        }

        public string ExportLink(string handler) => StepLink("report") + "&handler=" + handler;

        public string DataLink(string mode) => StepLink("data") + "&mode=" + mode;

        public string TargetLink(string step, string target)
        {
            var parameter = string.Equals(target, "plast", StringComparison.OrdinalIgnoreCase)
                ? (PlastParameters.All.Any(item => item.Key == Parameter) ? Parameter : "RemainingOil")
                : (MeasurementParameters.All.Any(item => item.Key == Parameter) ? Parameter : "OilRate");
            return StepLink(step)
                .Replace("Target=" + Target, "Target=" + target, StringComparison.OrdinalIgnoreCase)
                .Replace("Parameter=" + Parameter, "Parameter=" + parameter, StringComparison.OrdinalIgnoreCase);
        }

        public string RetroDataLink()
        {
            var from = DataFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var to = DataTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return $"/constructor/{Job.Id}/retro?mode={Mode}&Target={Target}&WellId={Uri.EscapeDataString(WellId ?? "")}&PlastId={Uri.EscapeDataString(PlastId ?? "")}&PeriodFrom={from}&PeriodTo={to}&Run=true&Parameter={Parameter}";
        }

        public string RetroLink(string mode, string? parameter = null)
        {
            var query = PeriodQuery(mode, parameter);
            if (Run)
                query += "&Run=true";
            return $"/constructor/{Job.Id}/retro?{query}";
        }

        public string ForecastLink(string mode, string? parameter = null)
        {
            var methods = string.Join("&", SelectedMethodKeys().Select(key => "Method=" + key));
            var query = $"{PeriodQuery(mode, parameter)}&Horizon={Horizon}&MaWindow={MaWindow}&{methods}";
            if (ForecastRun)
                query += "&ForecastRun=true";
            return $"/constructor/{Job.Id}/forecast?{query}";
        }

        private DateTime? ReadQueryDate(string key)
        {
            if (!Request.Query.TryGetValue(key, out var raw))
                return null;

            return DateTime.TryParseExact(
                raw.ToString(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date)
                ? date
                : null;
        }

        private string PeriodQuery(string mode, string? parameter = null)
        {
            var from = PeriodFrom?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var to = PeriodTo?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var selected = string.IsNullOrWhiteSpace(parameter) ? Parameter : parameter;
            return $"mode={mode}&Target={Target}&WellId={Uri.EscapeDataString(WellId ?? "")}&PlastId={Uri.EscapeDataString(PlastId ?? "")}&PeriodFrom={from}&PeriodTo={to}&Parameter={selected}";
        }

        private IEnumerable<string> SelectedMethodKeys()
        {
            var keys = (Method ?? Array.Empty<string>())
                .Where(ForecastMethods.IsKnown)
                .Select(ForecastMethods.Normalize)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return keys.Count == 0 ? new[] { ForecastMethods.ArpsModified } : keys;
        }

        private async Task<bool> BindJobAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().Include(item => item.Model)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return false;
            Job = job;
            ApplySettings();
            return true;
        }

        private void ApplySettings()
        {
            Settings = AnalysisSettings.Parse(Job.AnalysisSettingsJson);
            RetroMethod = string.IsNullOrWhiteSpace(Settings.RetroMethod) ? RetroMethods.Linear : Settings.RetroMethod;
            _terminalDecline = Settings.TerminalDeclinePerYear <= 0 ? 0.08 : Settings.TerminalDeclinePerYear;
            if ((Method == null || Method.Length == 0) && Settings.ForecastMethodKeys.Count > 0)
                Method = Settings.ForecastMethodKeys.ToArray();
            if (Request?.Query.ContainsKey("Horizon") != true && Settings.Horizon > 0)
                Horizon = Settings.Horizon;
            if (Request?.Query.ContainsKey("MaWindow") != true && Settings.MaWindow >= 2)
                MaWindow = Settings.MaWindow;
        }

        private async Task EnsureWorkspaceContextAsync(CancellationToken cancellationToken)
        {
            ActiveParameters = IsPlastTarget ? PlastParameters.All : MeasurementParameters.All;
            SelectedParameter = IsPlastTarget
                ? PlastParameters.Resolve(Parameter)
                : MeasurementParameters.Resolve(Parameter);
            Parameter = SelectedParameter.Key;
            Horizon = Horizon <= 0 ? _options.DefaultHorizonDays : Horizon;
            MaWindow = MaWindow < 2 ? _options.DefaultMaWindow : MaWindow;
            Network = await _db.Wells.AsNoTracking().Include(well => well.Measurements)
                .Where(well => well.ModelId == ModelId).OrderBy(well => well.Id).ToListAsync(cancellationToken);
            await _plasts.EnsureHistoryAsync(ModelId, cancellationToken);
            Plasts = await _db.Plasts.AsNoTracking().Where(plast => plast.ModelId == ModelId).OrderBy(plast => plast.Id).ToListAsync(cancellationToken);
            WellOptions = await _analysis.GetWellsAsync(ModelId, cancellationToken);
            PlastOptions = await _plasts.GetPlastOptionsAsync(ModelId, cancellationToken);
            if (string.IsNullOrWhiteSpace(WellId))
                WellId = WellOptions.FirstOrDefault()?.Id;
            if (string.IsNullOrWhiteSpace(PlastId))
                PlastId = PlastOptions.FirstOrDefault()?.Id;
            if (!PeriodFrom.HasValue || !PeriodTo.HasValue)
            {
                if (IsPlastTarget && !string.IsNullOrWhiteSpace(PlastId))
                {
                    var span = await _plasts.GetSpanAsync(ModelId, PlastId, cancellationToken);
                    DataFrom = span.From;
                    DataTo = span.To;
                }
                else if (!string.IsNullOrWhiteSpace(WellId))
                {
                    var span = await _analysis.GetMeasurementSpanAsync(ModelId, WellId, cancellationToken);
                    DataFrom = span.From;
                    DataTo = span.To;
                }

                PeriodTo ??= DataTo ?? Job.AsOfDate.Date;
                PeriodFrom ??= (PeriodTo ?? Job.AsOfDate.Date).AddDays(-(RetrospectiveCalculator.WindowDays - 1));
            }
        }

        private async Task ApplyPlansToOilForecastAsync(
            Dictionary<string, ForecastBundle> bucket,
            CancellationToken cancellationToken)
        {
            var oilKey = IsPlastTarget ? "DailyOilRate" : "OilRate";
            if (!bucket.TryGetValue(oilKey, out var oilBundle))
                return;

            List<GtmIntervention> plans;
            if (IsPlastTarget)
            {
                if (string.IsNullOrWhiteSpace(PlastId))
                    return;
                var wellIds = await _db.Wells.AsNoTracking()
                    .Where(well => well.ModelId == ModelId && well.PlastId == PlastId)
                    .Select(well => well.Id)
                    .ToListAsync(cancellationToken);
                plans = await _db.GtmInterventions.AsNoTracking()
                    .Where(item => item.ModelId == ModelId
                                   && item.Status != GtmInterventionStatuses.Cancelled
                                   && ((item.PlastId == PlastId)
                                       || (item.WellId != null && wellIds.Contains(item.WellId))))
                    .ToListAsync(cancellationToken);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(WellId))
                    return;
                plans = await _db.GtmInterventions.AsNoTracking()
                    .Where(item => item.ModelId == ModelId
                                   && item.WellId == WellId
                                   && item.Status != GtmInterventionStatuses.Cancelled)
                    .ToListAsync(cancellationToken);
            }

            AppliedPlansCount = plans.Count;
            if (plans.Count == 0)
            {
                AppliedPlansNotice = "Планов мероприятий по выбранному объекту нет — показан базовый прогноз.";
                return;
            }

            bucket[oilKey] = ForecastPlanAdjuster.Apply(oilBundle, plans, out var notice);
            AppliedPlansNotice = notice;
            if (SelectedParameter.Key == oilKey)
                ForecastResult = bucket[oilKey];
        }

        private async Task LoadBatchAsync(bool forecast, CancellationToken cancellationToken)
        {
            if (!PeriodFrom.HasValue || !PeriodTo.HasValue)
                return;

            BatchRows = new List<BatchCalcRow>();
            var objects = IsPlastTarget ? PlastOptions : WellOptions;
            var methods = SelectedMethodKeys().ToList();
            var paramKey = IsPlastTarget
                ? (PlastParameters.All.Any(item => item.Key == Parameter) ? Parameter : "RemainingOil")
                : (MeasurementParameters.All.Any(item => item.Key == Parameter) ? Parameter : "OilRate");

            foreach (var option in objects)
            {
                RetrospectiveAnalysisResult analysis;
                if (IsPlastTarget)
                    analysis = await _plasts.AnalyzeAsync(ModelId, option.Id, PeriodFrom.Value, PeriodTo.Value, cancellationToken);
                else
                    analysis = await _analysis.AnalyzeAsync(ModelId, option.Id, PeriodFrom.Value, PeriodTo.Value, cancellationToken);

                if (!analysis.IsSuccess || analysis.Days.Count(day => day.HasMeasurement) < 2)
                {
                    BatchRows.Add(new BatchCalcRow
                    {
                        ObjectId = option.Id,
                        Title = option.Title,
                        Success = false,
                        Message = analysis.ErrorMessage ?? analysis.Notice ?? "Недостаточно данных",
                        DetailUrl = BuildObjectLink(forecast, option.Id)
                    });
                    continue;
                }

                var line = analysis.Line(paramKey) ?? analysis.Lines.FirstOrDefault(item => item.IsReady);
                double? mae = null;
                double? eur = null;
                double? eurPlans = null;
                string? best = null;

                if (forecast && line is { IsReady: true })
                {
                    var measured = analysis.Days.Where(day => day.HasMeasurement).ToList();
                    var bundle = ForecastCalculator.Build(
                        measured, line.Key, line.Slope, line.Intercept,
                        PeriodTo.Value, Horizon, MaWindow, methods, _terminalDecline);
                    var bestMethod = bundle.Methods.OrderBy(item => item.Mae).FirstOrDefault();
                    mae = bestMethod?.Mae;
                    eur = bestMethod?.Eur;
                    best = bestMethod?.Title;

                    if (IncludePlans && (line.Key is "OilRate" or "DailyOilRate"))
                    {
                        List<GtmIntervention> plans;
                        if (IsPlastTarget)
                        {
                            var wellIds = await _db.Wells.AsNoTracking()
                                .Where(well => well.ModelId == ModelId && well.PlastId == option.Id)
                                .Select(well => well.Id)
                                .ToListAsync(cancellationToken);
                            plans = await _db.GtmInterventions.AsNoTracking()
                                .Where(item => item.ModelId == ModelId
                                               && item.Status != GtmInterventionStatuses.Cancelled
                                               && (item.PlastId == option.Id
                                                   || (item.WellId != null && wellIds.Contains(item.WellId))))
                                .ToListAsync(cancellationToken);
                        }
                        else
                        {
                            plans = await _db.GtmInterventions.AsNoTracking()
                                .Where(item => item.ModelId == ModelId
                                               && item.WellId == option.Id
                                               && item.Status != GtmInterventionStatuses.Cancelled)
                                .ToListAsync(cancellationToken);
                        }

                        if (plans.Count > 0)
                        {
                            var adjusted = ForecastPlanAdjuster.Apply(bundle, plans, out _);
                            var adjBest = adjusted.Methods.FirstOrDefault(item => item.Key == bestMethod?.Key)
                                          ?? adjusted.Methods.OrderBy(item => item.Mae).FirstOrDefault();
                            eurPlans = adjBest?.Eur;
                        }
                    }
                }

                BatchRows.Add(new BatchCalcRow
                {
                    ObjectId = option.Id,
                    Title = option.Title,
                    Success = true,
                    AverageFact = line?.AverageActual,
                    AnomalyDays = line?.AnomalyDayCount ?? analysis.AnomalyDayCount,
                    Mae = mae,
                    Eur = eur,
                    EurWithPlans = eurPlans,
                    BestMethod = best,
                    DetailUrl = BuildObjectLink(forecast, option.Id)
                });
            }

            Mode = "batch";
            Run = true;
            ForecastRun = forecast;
        }

        private string BuildObjectLink(bool forecast, string objectId)
        {
            var step = forecast ? "forecast" : "retro";
            var mode = forecast ? "chart" : "calc";
            var plans = forecast ? "&IncludePlans=" + (IncludePlans ? "true" : "false") : string.Empty;
            if (IsPlastTarget)
                return $"/constructor/{Job.Id}/{step}?mode={mode}&Target=plast&PlastId={Uri.EscapeDataString(objectId)}&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&Horizon={Horizon}&MaWindow={MaWindow}{plans}&{(forecast ? "ForecastRun" : "Run")}=true";
            return $"/constructor/{Job.Id}/{step}?mode={mode}&Target=well&WellId={Uri.EscapeDataString(objectId)}&PeriodFrom={PeriodFrom:yyyy-MM-dd}&PeriodTo={PeriodTo:yyyy-MM-dd}&Parameter={Parameter}&Horizon={Horizon}&MaWindow={MaWindow}{plans}&{(forecast ? "ForecastRun" : "Run")}=true";
        }

        private async Task<int> SaveRunAsync(string kind, CancellationToken cancellationToken)
        {
            var payload = new
            {
                result = Result,
                forecast = ForecastResult,
                forecasts = ForecastByParameter,
                plastResult = PlastResult,
                plastForecasts = PlastForecastByParameter,
                plastLife = PlastLife,
                batch = BatchRows,
                includePlans = IncludePlans,
                appliedPlansNotice = AppliedPlansNotice
            };
            var run = new AnalysisRun
            {
                JobId = Job.Id,
                Kind = kind,
                Target = Target,
                WellId = WellId,
                PlastId = PlastId,
                Parameter = Parameter,
                PeriodFrom = PeriodFrom.HasValue ? DateTime.SpecifyKind(PeriodFrom.Value.Date, DateTimeKind.Utc) : null,
                PeriodTo = PeriodTo.HasValue ? DateTime.SpecifyKind(PeriodTo.Value.Date, DateTimeKind.Utc) : null,
                HorizonDays = Horizon,
                ParametersJson = JsonSerializer.Serialize(new { Method, MaWindow, Horizon }),
                ResultJson = JsonSerializer.Serialize(payload),
                CreatedBy = _user.DisplayName,
                CreatedAt = DateTime.UtcNow
            };
            _db.AnalysisRuns.Add(run);
            await _db.SaveChangesAsync(cancellationToken);
            CurrentRun = run;
            return run.Id;
        }

        private async Task TryLoadSavedRunAsync(int runId, CancellationToken cancellationToken)
        {
            var run = await _db.AnalysisRuns.AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == runId && item.JobId == Job.Id, cancellationToken);
            if (run == null)
                return;
            CurrentRun = run;
            Run = run.Kind == AnalysisRunKinds.Retro || run.Kind == AnalysisRunKinds.Forecast;
            ForecastRun = run.Kind == AnalysisRunKinds.Forecast;

            if (!string.IsNullOrWhiteSpace(run.ResultJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(run.ResultJson);
                    if (doc.RootElement.TryGetProperty("includePlans", out var includePlansEl)
                        && includePlansEl.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        IncludePlans = includePlansEl.GetBoolean();
                    if (doc.RootElement.TryGetProperty("appliedPlansNotice", out var noticeEl)
                        && noticeEl.ValueKind == JsonValueKind.String)
                        AppliedPlansNotice = noticeEl.GetString();
                    if (doc.RootElement.TryGetProperty("batch", out var batchEl)
                        && batchEl.ValueKind == JsonValueKind.Array
                        && batchEl.GetArrayLength() > 0)
                    {
                        BatchRows = JsonSerializer.Deserialize<List<BatchCalcRow>>(batchEl.GetRawText()) ?? new();
                        Mode = "batch";
                        RunAll = true;
                        return;
                    }
                }
                catch (JsonException)
                {
                    // fall through to live recalculation
                }
            }

            await LoadAnalysisAsync(cancellationToken);
        }

        private async Task TryLoadLatestRunAsync(string kind, CancellationToken cancellationToken)
        {
            var run = await _db.AnalysisRuns.AsNoTracking()
                .Where(item => item.JobId == Job.Id && item.Kind == kind)
                .OrderByDescending(item => item.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (run == null)
                return;
            CurrentRun = run;
            RunId = run.Id;
            Run = true;
            ForecastRun = kind == AnalysisRunKinds.Forecast;
            await LoadAnalysisAsync(cancellationToken);
        }

        private async Task LoadAnalysisAsync(CancellationToken cancellationToken)
        {
            if (!PeriodFrom.HasValue || !PeriodTo.HasValue)
                return;

            if (IsPlastTarget)
            {
                if (string.IsNullOrWhiteSpace(PlastId))
                    return;
                Result = await _plasts.AnalyzeAsync(ModelId, PlastId, PeriodFrom.Value, PeriodTo.Value, cancellationToken);
                SelectedPlast = await _plasts.GetPlastAsync(ModelId, PlastId, cancellationToken);
                PlastLife = await _plasts.EstimateLifeAsync(ModelId, PlastId, PeriodTo.Value, cancellationToken);
                PlastResult = Result;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(WellId))
                    return;
                Result = await _analysis.AnalyzeAsync(ModelId, WellId, PeriodFrom.Value, PeriodTo.Value, cancellationToken);
            }

            if (Result != null)
                Result = HistoryBaseline.Apply(Result, RetroMethod, AnomalyThresholdPercent);

            var definitions = ActiveParameters;
            var needForecast = ForecastRun || Step == "report";
            if (needForecast && Result is { IsSuccess: true } && Result.Days.Count(day => day.HasMeasurement) > 1 && PeriodTo.HasValue)
            {
                var measured = Result.Days.Where(day => day.HasMeasurement).ToList();
                var methods = SelectedMethodKeys().ToList();
                ReservoirContext? flow = null;
                if (methods.Any(item => item is ForecastMethods.Fetkovich or ForecastMethods.Blasingame))
                    flow = await FlowContextAsync(cancellationToken);
                var bucket = IsPlastTarget ? PlastForecastByParameter : ForecastByParameter;
                bucket.Clear();
                foreach (var definition in definitions)
                {
                    if (IsStaticParameter(definition.Key))
                        continue;
                    var line = Result.Line(definition.Key);
                    if (line is not { IsReady: true })
                        continue;

                    bucket[definition.Key] = ForecastCalculator.Build(
                        measured,
                        definition.Key,
                        line.Slope,
                        line.Intercept,
                        PeriodTo.Value,
                        Horizon,
                        MaWindow,
                        methods,
                        _terminalDecline,
                        flow);
                }

                if (!IsPlastTarget)
                    ForecastByParameter = bucket;
                else
                    PlastForecastByParameter = bucket;

                if (IncludePlans)
                    await ApplyPlansToOilForecastAsync(bucket, cancellationToken);

                bucket.TryGetValue(SelectedParameter.Key, out var selectedForecast);
                ForecastResult = selectedForecast;
                if (Step == "forecast" && Mode != "table" && Mode != "batch")
                    ForecastJson = BuildForecastJson(bucket, definitions);
            }

            if (Step == "report")
            {
                await LoadReportPlastAsync(cancellationToken);
                Insights = ReportInsightBuilder.Build(CreateReportCore(), Network, Job.Model?.FieldName);
                ReportChartJson = BuildReportChartJson();
            }

            if (Result is not { IsSuccess: true } || Result.Days.Count == 0)
                return;

            var selectedKey = SelectedParameter.Key;
            ChartJson = JsonSerializer.Serialize(new
            {
                title = SelectedParameter.Title,
                unit = SelectedParameter.Unit,
                labels = Result.Days.Select(day => day.Date.ToString("dd.MM.yyyy")).ToArray(),
                fact = Result.Days.Select(day => FactOf(day, selectedKey)).ToArray(),
                calculated = Result.Days.Select(day => CalculatedOf(day, selectedKey)).ToArray(),
                upper = Result.Days.Select(day => Band(CalculatedOf(day, selectedKey), 1)).ToArray(),
                lower = Result.Days.Select(day => Band(CalculatedOf(day, selectedKey), -1)).ToArray(),
                anomaly = Result.Days.Select(day => AnomalyOf(day, selectedKey)).ToArray()
            });

            double?[] Series(string key) => Result.Days.Select(day => FactOf(day, key)).ToArray();
            ParameterChartJson = JsonSerializer.Serialize(new
            {
                labels = Result.Days.Select(day => day.Date.ToString("dd.MM.yyyy")).ToArray(),
                series = definitions.ToDictionary(item => item.Key, item => Series(item.Key)),
                titles = definitions.ToDictionary(item => item.Key, item => item.Title),
                units = definitions.ToDictionary(item => item.Key, item => item.Unit),
                calculated = definitions.ToDictionary(
                    item => item.Key,
                    item => Result.Days.Select(day => CalculatedOf(day, item.Key)).ToArray()),
                anomaly = Result.Days.Select(day => AnomalyOf(day, selectedKey)).ToArray()
            });
        }

        private async Task<ReservoirContext> FlowContextAsync(CancellationToken cancellationToken)
        {
            var pvt = await _pvt.GetAsync(ModelId, cancellationToken);
            IEnumerable<Measurement> measures;
            Plast? plast;
            if (IsPlastTarget)
            {
                plast = SelectedPlast ?? await _plasts.GetPlastAsync(ModelId, PlastId ?? string.Empty, cancellationToken);
                measures = Network
                    .Where(well => plast == null || well.PlastId == plast.Id)
                    .SelectMany(well => well.Measurements);
            }
            else
            {
                var well = Network.FirstOrDefault(item => item.Id == WellId);
                plast = Plasts.FirstOrDefault(item => item.Id == well?.PlastId) ?? SelectedPlast;
                measures = well?.Measurements ?? new List<Measurement>();
            }

            var producers = Network.Count(item => item.WellType is "WELL" or "Oil" or "Gas" or "Producer");
            var context = FetkovichBlasingame.Estimate(measures.ToList(), plast, pvt, Math.Max(1, producers));
            FlowSummary = context.Summary;
            return context;
        }

        private async Task LoadReportPlastAsync(CancellationToken cancellationToken)
        {
            if (!IsPlastTarget)
            {
                var owner = Network.FirstOrDefault(well => string.Equals(well.Id, WellId, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(owner?.PlastId))
                    PlastId = owner.PlastId;
            }

            if (string.IsNullOrWhiteSpace(PlastId))
                PlastId = PlastOptions.FirstOrDefault()?.Id ?? Plasts.FirstOrDefault()?.Id;
            if (string.IsNullOrWhiteSpace(PlastId) || !PeriodFrom.HasValue || !PeriodTo.HasValue)
                return;

            PlastResult = await _plasts.AnalyzeAsync(ModelId, PlastId, PeriodFrom.Value, PeriodTo.Value, cancellationToken);
            SelectedPlast = await _plasts.GetPlastAsync(ModelId, PlastId, cancellationToken);
            PlastLife = await _plasts.EstimateLifeAsync(ModelId, PlastId, PeriodTo.Value, cancellationToken);

            if (PlastResult is not { IsSuccess: true } || PlastResult.Days.Count(day => day.HasMeasurement) <= 1)
                return;

            var measured = PlastResult.Days.Where(day => day.HasMeasurement).ToList();
            var methods = SelectedMethodKeys().ToList();
            PlastForecastByParameter.Clear();
            foreach (var definition in PlastParameters.All)
            {
                if (IsStaticParameter(definition.Key))
                    continue;
                var line = PlastResult.Line(definition.Key);
                if (line is not { IsReady: true })
                    continue;
                PlastForecastByParameter[definition.Key] = ForecastCalculator.Build(
                    measured, definition.Key, line.Slope, line.Intercept,
                    PeriodTo.Value, Horizon, MaWindow, methods, _terminalDecline);
            }
        }

        private static bool IsStaticParameter(string key) =>
            key is "Temperature" or "Porosity" or "Permeability";

        private static double? FactOf(RetrospectiveDayRow day, string key) =>
            day.Parameters.TryGetValue(key, out var value) && value.HasFact ? value.Fact : null;

        private static double CalculatedOf(RetrospectiveDayRow day, string key) =>
            day.Parameters.TryGetValue(key, out var value) ? value.Calculated : 0;

        private static bool AnomalyOf(RetrospectiveDayRow day, string key) =>
            day.Parameters.TryGetValue(key, out var value) && value.IsAnomaly;

        private string? BuildForecastJson(
            IReadOnlyDictionary<string, ForecastBundle> source,
            IReadOnlyList<ParameterDefinition> definitions)
        {
            if (source.Count == 0)
                return null;

            var palette = new Dictionary<string, string>
            {
                ["OilRate"] = "#2f80ed",
                ["LiquidRate"] = "#22a06b",
                ["GasRate"] = "#7c3aed",
                ["WaterRate"] = "#0ea5e9",
                ["BHP"] = "#f59e0b",
                ["WHP"] = "#ef4444",
                ["Temperature"] = "#111827",
                ["ReservoirPressure"] = "#f59e0b",
                ["RemainingOil"] = "#2f80ed",
                ["RemainingGas"] = "#7c3aed",
                ["DailyOilRate"] = "#22a06b",
                ["DailyGasRate"] = "#0ea5e9",
                ["WaterCut"] = "#0ea5e9",
                ["RecoveryFactorOil"] = "#ef4444",
                ["RecoveryFactorGas"] = "#fd7e14",
                ["Porosity"] = "#64748b",
                ["Permeability"] = "#111827"
            };
            var dashes = new Dictionary<string, int[]>
            {
                [ForecastMethods.Arps] = new[] { 6, 4 },
                [ForecastMethods.ArpsExp] = new[] { 6, 4 },
                [ForecastMethods.ArpsHyp] = new[] { 10, 3 },
                [ForecastMethods.Base] = new[] { 2, 2 },
                [ForecastMethods.MovingAverage] = new[] { 8, 3, 2, 3 },
                [ForecastMethods.Trend] = new[] { 1, 3 }
            };

            var lookup = definitions.ToDictionary(item => item.Key);
            var parameters = source
                .Where(item => item.Value.Points.Count > 0)
                .ToDictionary(
                    item => item.Key,
                    item =>
                    {
                        var definition = lookup.GetValueOrDefault(item.Key)
                                         ?? new ParameterDefinition { Key = item.Key, Title = item.Key, Unit = "" };
                        return new
                        {
                            title = definition.Title,
                            unit = definition.Unit,
                            color = palette.GetValueOrDefault(item.Key, "#2f80ed"),
                            fact = item.Value.Points.Select(point => point.Fact).ToArray(),
                            forecastFrom = item.Value.Points.ToList().FindIndex(point => point.IsForecast),
                            methods = item.Value.Methods.ToDictionary(
                                method => method.Key,
                                method => new
                                {
                                    title = method.Title,
                                    dash = dashes.GetValueOrDefault(method.Key, new[] { 6, 4 }),
                                    values = item.Value.Points.Select(point =>
                                        point.Values.TryGetValue(method.Key, out var number) ? (double?)number : null).ToArray()
                                })
                        };
                    });

            if (parameters.Count == 0)
                return null;

            return JsonSerializer.Serialize(new
            {
                labels = source.Values.First(item => item.Points.Count > 0).Points
                    .Select(point => point.Date.ToString("dd.MM.yyyy")).ToArray(),
                selected = SelectedParameter.Key,
                parameters
            });
        }

        public async Task<IActionResult> OnGetExcelAsync(int id, CancellationToken cancellationToken)
        {
            if (!await PrepareExportAsync(id, cancellationToken))
                return NotFound();

            return File(_reports.BuildExcel(CreateReport()),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                DownloadName("xlsx"));
        }

        public async Task<IActionResult> OnGetPdfAsync(int id, CancellationToken cancellationToken)
        {
            if (!await PrepareExportAsync(id, cancellationToken))
                return NotFound();

            return File(_reports.BuildPdf(CreateReport()), "application/pdf", DownloadName("pdf"));
        }

        private async Task<bool> PrepareExportAsync(int id, CancellationToken cancellationToken)
        {
            var job = await _db.ConstructorJobs.AsNoTracking().Include(item => item.Model)
                .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (job == null)
                return false;

            Job = job;
            Step = "report";
            Horizon = Horizon <= 0 ? 30 : Horizon;
            MaWindow = MaWindow < 2 ? 3 : MaWindow;
            Network = await _db.Wells.AsNoTracking().Include(well => well.Measurements)
                .Where(well => well.ModelId == ModelId)
                .OrderBy(well => well.Id).ToListAsync(cancellationToken);
            await _plasts.EnsureHistoryAsync(ModelId, cancellationToken);
            Plasts = await _db.Plasts.AsNoTracking().Where(plast => plast.ModelId == ModelId).OrderBy(plast => plast.Id).ToListAsync(cancellationToken);
            PlastOptions = await _plasts.GetPlastOptionsAsync(ModelId, cancellationToken);
            Target = "well";
            ActiveParameters = MeasurementParameters.All;
            if (string.IsNullOrWhiteSpace(WellId))
                WellId = (await _analysis.GetWellsAsync(ModelId, cancellationToken)).FirstOrDefault()?.Id;
            if (string.IsNullOrWhiteSpace(PlastId))
                PlastId = PlastOptions.FirstOrDefault()?.Id;

            if (!string.IsNullOrWhiteSpace(WellId))
            {
                var span = await _analysis.GetMeasurementSpanAsync(ModelId, WellId, cancellationToken);
                DataFrom = span.From;
                DataTo = span.To;
            }

            PeriodFrom ??= DataFrom ?? Job.AsOfDate.Date.AddDays(-(RetrospectiveCalculator.WindowDays - 1));
            PeriodTo ??= DataTo ?? Job.AsOfDate.Date;
            await LoadAnalysisAsync(cancellationToken);
            return Result is { IsSuccess: true } || PlastResult is { IsSuccess: true };
        }

        private ActualizationReportData CreateReport()
        {
            var report = CreateReportCore();
            report.Insights = Insights ?? ReportInsightBuilder.Build(report, Network, Job.Model?.FieldName);
            return report;
        }

        private ActualizationReportData CreateReportCore() => new()
        {
            JobName = Job.Name,
            ModelName = Job.Model?.Name ?? string.Empty,
            FieldName = Job.Model?.FieldName ?? string.Empty,
            WellTitle = (IsPlastTarget ? null : Result)?.WellTitle
                        ?? (!IsPlastTarget ? WellId : null)
                        ?? Result?.WellTitle
                        ?? WellId
                        ?? string.Empty,
            PeriodFrom = Result?.WindowStart ?? PlastResult?.WindowStart ?? PeriodFrom ?? Job.AsOfDate,
            PeriodTo = Result?.AsOfDate ?? PlastResult?.AsOfDate ?? PeriodTo ?? Job.AsOfDate,
            Horizon = Horizon,
            Retro = IsPlastTarget ? new RetrospectiveAnalysisResult() : Result ?? new RetrospectiveAnalysisResult(),
            Forecasts = IsPlastTarget ? new Dictionary<string, ForecastBundle>() : ForecastByParameter,
            Plast = SelectedPlast,
            PlastRetro = PlastResult ?? (IsPlastTarget ? Result : null) ?? new RetrospectiveAnalysisResult(),
            PlastForecasts = PlastForecastByParameter,
            PlastLife = PlastLife
        };

        private string? BuildReportChartJson()
        {
            var well = IsPlastTarget ? null : Result;
            var plast = PlastResult ?? (IsPlastTarget ? Result : null);
            if ((well is not { IsSuccess: true } || well.Days.Count == 0)
                && (plast is not { IsSuccess: true } || plast.Days.Count == 0))
                return null;

            object? wellBlock = null;
            if (well is { IsSuccess: true, Days.Count: > 0 })
            {
                object? forecast = null;
                if (ForecastByParameter.TryGetValue("OilRate", out var bundle) && bundle.Points.Count > 0)
                {
                    forecast = new
                    {
                        labels = bundle.Points.Select(point => point.Date.ToString("dd.MM.yyyy")).ToArray(),
                        fact = bundle.Points.Select(point => point.Fact).ToArray(),
                        methods = bundle.Methods.ToDictionary(
                            method => method.Key,
                            method => new
                            {
                                title = method.Title,
                                best = method.Key == bundle.BestKey,
                                values = bundle.Points.Select(point =>
                                    point.Values.TryGetValue(method.Key, out var number) ? (double?)number : null).ToArray()
                            })
                    };
                }

                wellBlock = new
                {
                    labels = well.Days.Select(day => day.Date.ToString("dd.MM.yyyy")).ToArray(),
                    oilFact = well.Days.Select(day => FactOf(day, "OilRate")).ToArray(),
                    oilCalculated = well.Days.Select(day => CalculatedOf(day, "OilRate")).ToArray(),
                    oilAnomaly = well.Days.Select(day => AnomalyOf(day, "OilRate")).ToArray(),
                    anomalyCounts = well.Lines.Select(line => new { title = line.Title, count = line.AnomalyDayCount }).ToArray(),
                    rates = new
                    {
                        oil = well.Days.Select(day => FactOf(day, "OilRate")).ToArray(),
                        liquid = well.Days.Select(day => FactOf(day, "LiquidRate")).ToArray(),
                        water = well.Days.Select(day => FactOf(day, "WaterRate")).ToArray()
                    },
                    forecast
                };
            }

            object? plastBlock = null;
            if (plast is { IsSuccess: true, Days.Count: > 0 })
            {
                object? plastForecast = null;
                if (PlastForecastByParameter.TryGetValue("RemainingOil", out var plastBundle) && plastBundle.Points.Count > 0)
                {
                    plastForecast = new
                    {
                        labels = plastBundle.Points.Select(point => point.Date.ToString("dd.MM.yyyy")).ToArray(),
                        fact = plastBundle.Points.Select(point => point.Fact).ToArray(),
                        methods = plastBundle.Methods.ToDictionary(
                            method => method.Key,
                            method => new
                            {
                                title = method.Title,
                                best = method.Key == plastBundle.BestKey,
                                values = plastBundle.Points.Select(point =>
                                    point.Values.TryGetValue(method.Key, out var number) ? (double?)number : null).ToArray()
                            })
                    };
                }

                plastBlock = new
                {
                    labels = plast.Days.Select(day => day.Date.ToString("dd.MM.yyyy")).ToArray(),
                    pressure = plast.Days.Select(day => FactOf(day, "ReservoirPressure")).ToArray(),
                    remainingOil = plast.Days.Select(day => FactOf(day, "RemainingOil")).ToArray(),
                    remainingGas = plast.Days.Select(day => FactOf(day, "RemainingGas")).ToArray(),
                    waterCut = plast.Days.Select(day => FactOf(day, "WaterCut")).ToArray(),
                    dailyOil = plast.Days.Select(day => FactOf(day, "DailyOilRate")).ToArray(),
                    forecast = plastForecast,
                    life = PlastLife == null ? null : new
                    {
                        oilDays = PlastLife.OilLifeDays,
                        gasDays = PlastLife.GasLifeDays,
                        summary = PlastLife.Summary
                    }
                };
            }

            return JsonSerializer.Serialize(new { well = wellBlock, plast = plastBlock });
        }

        private string DownloadName(string extension)
        {
            var safe = string.Concat((Job.Name ?? "report").Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch));
            return $"Otchet_{safe}.{extension}";
        }

        private static string DefaultMode(string step) => step switch
        {
            "retro" => "calc",
            "forecast" => "chart",
            "report" => "print",
            _ => "table"
        };

        private double Band(double calculated, int sign)
        {
            var factor = 1 + sign * AnomalyThresholdPercent / 100d;
            return Math.Round(calculated * factor, RetrospectiveCalculator.RateDecimals, MidpointRounding.AwayFromZero);
        }
    }
}
