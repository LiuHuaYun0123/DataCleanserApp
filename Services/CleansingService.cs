using ProductDataIngestion.Models;
using ProductDataIngestion.Repositories;
using ProductDataIngestion.Utils;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Linq; // ToDictionary を使うために必要
using System.Threading.Tasks;

namespace ProductDataIngestion.Services
{
    /// <summary>
    /// データクレンジングのメインロジックを担うクラス。
    /// </summary>
    public class CleansingService
    {
        private readonly IClProductAttrRepository _productAttrRepo;
        private readonly IAttributeDefinitionRepository _definitionRepo;
        private readonly ICleansePolicyRepository _policyRepo;
        private readonly IRefTableMapRepository _refTableMapRepo;
        private readonly IBrandSourceMapRepository _brandSourceMapRepo;
        private readonly IMBrandGRepository _mBrandGRepo;
        private readonly IMCompanyRepository _companyRepo;
        private readonly IAttrSourceMapRepository _attrSourceMapRepository;
        private readonly ICategorySourceMapRepository _categorySourceMapRepo;
        private readonly IMCategoryGRepository _mCategoryGRepo;
        private readonly IMListItemGRepository _mlistItemGRepo;
        private readonly IRefResolverRepository _refResolverRepo;
        private readonly IMCleanseRuleSetRepository _cleanseRuleSetRepo;
        private readonly IBatchRunRepository _batchRunRepo;
        private Dictionary<string, AttributeDefinition> _definitionCache = new();
        private Dictionary<string, CleansePolicy> _policyCache = new();
        private Dictionary<string, RefTableMap> _refTableMapCache = new();
        private Dictionary<long, MCleanseRuleSet> _cleanseRuleSetCache = new();
        private Dictionary<string, MListItemG> _mListItemGCache = new();
        private Dictionary<string, BatchRun> _batchRunCache = new();

        public CleansingService(
            IClProductAttrRepository productAttrRepo,
            IAttributeDefinitionRepository definitionRepo,
            ICleansePolicyRepository policyRepo,
            IRefTableMapRepository refTableMapRepo,
            IBrandSourceMapRepository brandSourceMapRepo,
            IMBrandGRepository mBrandGRepo,
            IMCompanyRepository companyRepo,
            IAttrSourceMapRepository attrSourceMapRepository,
            ICategorySourceMapRepository categorySourceMapRepo,
            IMCategoryGRepository mCategoryGRepo,
            IMListItemGRepository mlistItemGRepo,
            IRefResolverRepository refResolverRepo,
            IMCleanseRuleSetRepository cleanseRuleSetRepo,
            IBatchRunRepository batchRunRepo)
        {
            _productAttrRepo = productAttrRepo;
            _definitionRepo = definitionRepo;
            _policyRepo = policyRepo;
            _refTableMapRepo = refTableMapRepo;
            _brandSourceMapRepo = brandSourceMapRepo;
            _mBrandGRepo = mBrandGRepo;
            _companyRepo = companyRepo;
            _attrSourceMapRepository = attrSourceMapRepository;
            _categorySourceMapRepo = categorySourceMapRepo;
            _mCategoryGRepo = mCategoryGRepo;
            _mlistItemGRepo = mlistItemGRepo;
            _refResolverRepo = refResolverRepo;
            _cleanseRuleSetRepo = cleanseRuleSetRepo;
            _batchRunRepo = batchRunRepo;
        }

        public async Task InitializeAsync()
        {
            Logger.Info("キャッシュをロードしています...");

            await Task.WhenAll(
                // 項目定義マスタ(m_attr_definition)から全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _definitionRepo.GetAllAttrDefinitionAsync();
                    _definitionCache = items.ToDictionary(i => i.AttrCd);
                }),

                // クレンジングルールセット（m_cleanse_rule_set）を全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _cleanseRuleSetRepo.GetAllAsync();
                    _cleanseRuleSetCache = items.ToDictionary(i => i.RuleSetId);
                }),

                // クレンジングポリシーテーブル（m_attr_cleanse_policy）を全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _policyRepo.GetAllAsync();
                    _policyCache = items.ToDictionary(i => i.AttrCd);
                }),

                // 参照マスタ対応マップテーブル(m_ref_table_map)から全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _refTableMapRepo.GetAllAsync();
                    _refTableMapCache = items.ToDictionary(i => i.AttrCd);
                }),

                // バッチ実行管理テーブル(batch_run)から全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _batchRunRepo.GetAllAsync();
                    _batchRunCache = items.ToDictionary(i => i.BatchId);
                }),

                // Gアイテムリストマスタ(m_list_item_g)から全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _mlistItemGRepo.GetAllAsync();
                    _mListItemGCache = items.ToDictionary(i => i.GItemCd);
                })
                );
            Logger.Info("キャッシュをロードしました！");
        }

        public async Task StartCleanseAsync(string batchId)
        {
            var batch = await _batchRunRepo.GetByBatchIdAsync(batchId);
            if (batch == null)
            {
                Logger.Error($"batch_id={batchId} が見つかりません。上流の登録を確認してください。");
                throw new InvalidOperationException($"batch_id={batchId} not found.");
            }

            // counts_json 解析
            var counts = string.IsNullOrWhiteSpace(batch.CountsJson)
                ? new Dictionary<string, object>()
                : JsonSerializer.Deserialize<Dictionary<string, object>>(batch.CountsJson) ?? new();

            // CLEANSE を初期化
            counts["CLEANSE"] = new Dictionary<string, int>
            {
                ["read"] = 0,
                ["ok"] = 0,
                ["warn"] = 0,
                ["ng"] = 0
            };

            batch.BatchStatus = "RUNNING"; // ステップが存在＆開始
            batch.CountsJson = JsonSerializer.Serialize(counts);
            batch.StartedAt = DateTime.UtcNow;
            batch.UpdAt = DateTime.UtcNow;

            await _batchRunRepo.UpdateAsync(batch);
            Logger.Info($"CLEANSE 初期化完了 (batch_id={batchId})");
        }

        // cl_product_attrからすべての属性を取得し、クレンジングを実行
        public async Task ProcessAllAttributesAsync(string batchId)
        {

            var batchRun = await _batchRunRepo.GetByBatchIdAsync(batchId);

            // cl_product_attr から「未処理（value_* が NULL）」のみ抽出
            var candidates = await _productAttrRepo.GetImportAttributesAsync(batchId);

            // クレンジング対象の属性抽出
            var allAttributes = candidates
                .Where(a => a.BatchId == batchId)
                .Where(a => a.ValueText == null && a.ValueNum == null && a.ValueDate == null && a.ValueCd == null)
                .ToList();

            // 最新 is_active=TRUE のルールセットのバージョンを取得
            var latestRule = GetLatestActiveRuleSet();
            var latestRuleVersion = latestRule?.RuleVersion
                                    ?? latestRule?.RuleSetId.ToString(); // もしバージョンがなければIDを使う

            int read = 0, ok = 0, warn = 0, ng = 0;

            foreach (var attr in allAttributes)
            {
                read++;

                // 処理対象となる各属性に最新のルールバージョンを設定
                attr.RuleVersion = latestRuleVersion;

                try
                {
                    await ProcessSingleAttributeAsync(attr, batchRun);

                    switch (attr.QualityStatus)
                    {
                        case "OK": ok++; break;
                        case "WARN": warn++; break;
                        case "NG": ng++; break;
                        default:
                            // QualityStatus が設定されていない場合は WARN として???
                            warn++;
                            break;
                    }
                }
                catch (Exception ex)
                {
                    ng++;
                    attr.QualityStatus = "NG";
                    attr.QualityDetailJson = $"{{\"error\":\"{ex.Message}\"}}";
                    await _productAttrRepo.UpdateProductAttrAsync(attr);

                    Logger.Error($"属性処理中に例外: attr_cd={attr.AttrCd}, error={ex}");
                }
            }
            //快写！！!!！！！！！！
            //await UpdateCleanseCountAsync(batchId, read, ok, warn, ng);
        }

        // 属性をクレンジング(一つずつ？)
        private async Task ProcessSingleAttributeAsync(ClProductAttr attr, BatchRun batchRun)
        {
            // 定義とポリシーをキャッシュから取得
            if (!_definitionCache.TryGetValue(attr.AttrCd, out var definition) ||
                !_policyCache.TryGetValue(attr.AttrCd, out var policy))
            {
                Logger.Warn($"警告: 項目コード '{attr.AttrCd}' の定義またはポリシーが見つかりません。処理をスキップします。");

                attr.QualityStatus = "NG";
                attr.QualityDetailJson = QualityLogHelper.BuildQualityDetail(
                    result: attr.QualityStatus,
                    reasonCd: "Null",
                    message: "定義またはポリシーが見つかりません。",
                    sourceRaw: attr.SourceRaw
                );
                await _productAttrRepo.UpdateProductAttrAsync(attr);
                return;
            }

            switch (policy.DataType)
            {
                case "REF":
                    await HandleRefTypeAsync(attr, definition, policy, batchRun);
                    break;
                case "LIST":
                    await HandleListTypeAsync(attr, definition, policy, batchRun);
                    break;
                case "TEXT":
                case "NUM":
                case "TIMESTAMPTZ":
                    await HandleNormalizeTypeAsync(attr, definition, policy, batchRun);
                    break;
                default:
                    attr.QualityStatus = "NG";

                    attr.QualityDetailJson = QualityLogHelper.BuildQualityDetail(
                        result: attr.QualityStatus,
                        reasonCd: policy.MatcherKind ?? "UNSUPPORTED_TYPE",
                        message: $"未対応のデータタイプです: {policy.DataType}",
                        sourceRaw: attr.SourceRaw
                    );
                    await _productAttrRepo.UpdateProductAttrAsync(attr);
                    break;
            }
        }

        // REFタイプの属性を処理
        private async Task HandleRefTypeAsync(ClProductAttr attr, AttributeDefinition definition, CleansePolicy policy, BatchRun batchRun)
        {
            if (!_refTableMapCache.TryGetValue(attr.AttrCd, out var refMap))
            {
                Logger.Warn($"警告: 参照マスタ対応マップの中で、項目コード '{attr.AttrCd}' が見つかりません。処理をスキップします。");

                attr.QualityStatus = "NG";
                attr.QualityDetailJson = QualityLogHelper.BuildQualityDetail(
                    result: attr.QualityStatus,
                    reasonCd: policy.MatcherKind,
                    message: "参照マップ（m_ref_table_map）定義が存在しません。",
                    sourceRaw: attr.SourceRaw
                );

                attr.ProvenanceJson = QualityLogHelper.BuildProvenance(
                    ruleSetId: policy.RuleSetId,
                    ruleVersion: attr.RuleVersion,
                    policyId: policy.PolicyId,
                    attrCd: attr.AttrCd,
                    matcherKind: policy.MatcherKind,
                    stepNo: policy.StepNo,
                    sourceRaw: attr.SourceRaw,
                    groupCompanyCd: batchRun.GroupCompanyCd,
                    batchId: batchRun.GroupCompanyCd,
                    tempRowId: attr.TempRowId.ToString(),
                    workerId: "cleanse-worker-1"
                );

                await _productAttrRepo.UpdateProductAttrAsync(attr);
                return;
            }

            string? finalValueCd = null;
            string? finalValueText = null;

            // 通用解析（JOIN も単表も対応）
            var (valueCd, valueText) = await _refResolverRepo.ResolveAsync(refMap, attr.SourceId, attr.SourceLabel);

            if (valueCd != null || valueText != null)
            {
                finalValueCd = valueCd;
                finalValueText = valueText;
            }
            else
            {
                Logger.Warn($"INFO: 参照結果なし (attr_cd={attr.AttrCd}, source_id={attr.SourceId}, source_label={attr.SourceLabel})");
            }

            if (finalValueCd != null || finalValueText != null)
            {
                attr.ValueCd = finalValueCd;
                attr.ValueText = finalValueText;

                await _productAttrRepo.UpdateProductAttrAsync(attr);

                Logger.Info($"SUCCESS: 更新完了 (attr_cd={attr.AttrCd}, source_id={attr.SourceId}, value_cd={attr.ValueCd}, value_text={attr.ValueText})");
            }
        }
        // LISTタイプの属性を処理
        private async Task HandleListTypeAsync(ClProductAttr attr, AttributeDefinition definition, CleansePolicy policy, BatchRun batchRun)
        {
            Logger.Info($"LIST型処理開始: attr_cd={attr.AttrCd}, source_id={attr.SourceId}, source_label={attr.SourceLabel}");

            // Step 1: cl_product_attr .source_id+source_label
            // とattr_source_map .source_attr_id+source_attr_nm 一致場合、g_list_item_id を検索
            var gListItemId = await _attrSourceMapRepository.FindBySourceDataAsync(attr.SourceId, attr.SourceLabel);
            if (gListItemId == null)
            {
                Logger.Warn($"警告: attr_source_map に一致するレコードが見つかりません (source_id={attr.SourceId}, source_label={attr.SourceLabel})");
                return;
            }

            // Step 2: m_list_item_g で g_list_item_id を検索
            var listItem = await _mlistItemGRepo.GetByListItemIdAsync(gListItemId.Value);
            if (listItem == null)
            {
                Logger.Warn($"警告: m_list_item_g に一致する g_list_item_id={gListItemId.Value} のレコードが見つかりません");
                return;
            }

            // Step 3: cl_product_attr に value_cd, value_text, g_list_item_id を設定
            attr.ValueCd = listItem.GItemCd;
            attr.ValueText = listItem.GItemLabel;

            // Step 4: 更新
            await _productAttrRepo.UpdateProductAttrAsync(attr);

            Logger.Info($"LIST型処理完了: value_cd={listItem.GItemCd}, value_text={listItem.GItemLabel}");
        }

        // TEXT / NUM / DATE タイプの属性を処理
        private async Task HandleNormalizeTypeAsync(ClProductAttr attr, AttributeDefinition definition, CleansePolicy policy, BatchRun batchRun)
        {
            if (string.IsNullOrWhiteSpace(attr.SourceRaw))
            {
                attr.QualityStatus = "NG";
                attr.QualityDetailJson = "{\"error\":\"empty_source_raw\"}";
                await _productAttrRepo.UpdateProductAttrAsync(attr);
                return;
            }

            string raw = attr.SourceRaw.Trim();
            string? valueText = null;
            decimal? valueNum = null;
            DateTime? valueDate = null;

            try
            {
                switch (definition.DataType)
                {
                    case "TEXT":
                        valueText = NormalizeHelper.NormalizeText(raw);
                        break;
                    case "NUM":
                        valueNum = NormalizeHelper.NormalizeNumber(raw);
                        break;
                    case "TIMESTAMPTZ":
                        valueDate = NormalizeHelper.NormalizeDate(raw);
                        break;
                    default:
                        Logger.Warn($"未対応のデータタイプ: {definition.DataType} (attr_cd={attr.AttrCd})");
                        break;
                }


                attr.ValueText = valueText;
                attr.ValueNum = valueNum;
                attr.ValueDate = valueDate;
                attr.QualityStatus = "OK";
                attr.QualityDetailJson = null;
            }
            catch (Exception ex)
            {
                // 正規化失敗時
                attr.QualityStatus = "NG";
                attr.QualityDetailJson = $"{{\"error\":\"{ex.Message}\"}}";
            }

            await _productAttrRepo.UpdateProductAttrAsync(attr);
        }

        private MCleanseRuleSet? GetLatestActiveRuleSet()
        {
            // 你之前的 repo: ORDER BY released_at DESC, WHERE is_active=TRUE
            // 这里按同样思路在缓存中过滤一次
            return _cleanseRuleSetCache
                .Select(kv => kv.Value)
                .Where(r => r.IsActive)                 // 需要 MCleanseRuleSet 有 IsActive
                .OrderByDescending(r => r.ReleasedAt)   // 需要 ReleasedAt（如果没有就按 RuleSetId 降序）
                .FirstOrDefault();
        }

    }
}