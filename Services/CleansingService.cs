using ProductDataIngestion.Models;
using ProductDataIngestion.Repositories;
using ProductDataIngestion.Utils;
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
        private Dictionary<string, AttributeDefinition> _definitionCache = new();
        private Dictionary<string, CleansePolicy> _policyCache = new();
        private Dictionary<string, RefTableMap> _refTableMapCache = new();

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
            IRefResolverRepository refResolverRepo)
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
        }

        public async Task InitializeAsync()
        {
            Logger.Info("キャッシュをロードしています...");
            await Task.WhenAll(
                // 項目定義マスタから全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _definitionRepo.GetAllAttrDefinitionAsync();
                    _definitionCache = items.ToDictionary(i => i.AttrCd);
                }),
                // クレンジングルール定義テーブルから全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _policyRepo.GetAllAsync();
                    _policyCache = items.ToDictionary(i => i.AttrCd);
                }),
                // 参照マスタ対応マップテーブルから全件取得してキャッシュに保存
                Task.Run(async () =>
                {
                    var items = await _refTableMapRepo.GetAllAsync();
                    _refTableMapCache = items.ToDictionary(i => i.AttrCd);
                })
            );
            Logger.Info("キャッシュをロードしました！");
        }

        // cl_product_attrからすべての属性を取得し、クレンジングを実行
        public async Task ProcessAllAttributesAsync()
        {
            var allAttributes = await _productAttrRepo.GetImportAttributesAsync();
            foreach (var attr in allAttributes)
            {
                await ProcessSingleAttributeAsync(attr);
            }
        }

        // 属性をクレンジング(一つずつ？)
        private async Task ProcessSingleAttributeAsync(ClProductAttr attr)
        {
            // 定義とポリシーをキャッシュから取得
            if (!_definitionCache.TryGetValue(attr.AttrCd, out var definition) ||
                !_policyCache.TryGetValue(attr.AttrCd, out var policy))
            {
                Logger.Info($"警告: 項目コード '{attr.AttrCd}' の定義またはポリシーが見つかりません。処理をスキップします。");
                return;
            }

            switch (policy.DataType)
            {
                case "REF":
                    await HandleRefTypeAsync(attr, definition, policy);
                    break;
                case "LIST":
                    await HandleListTypeAsync(attr, definition, policy);
                    break;
                case "TEXT":
                case "NUM":
                    // await HandleTextTypeAsync(attr, definition, policy);
                    break;
            }
        }

        // REFタイプの属性を処理
        private async Task HandleRefTypeAsync(ClProductAttr attr, AttributeDefinition definition, CleansePolicy policy)
        {
            if (!_refTableMapCache.TryGetValue(attr.AttrCd, out var refMap))
            {
                Logger.Info($"警告: 参照マスタ対応マップの中で、項目コード '{attr.AttrCd}' が見つかりません。処理をスキップします。");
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
                Logger.Info($"INFO: 参照結果なし (attr_cd={attr.AttrCd}, source_id={attr.SourceId}, source_label={attr.SourceLabel})");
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
        private async Task HandleListTypeAsync(ClProductAttr attr, AttributeDefinition definition, CleansePolicy policy)
        {
            Logger.Info($"LIST型処理開始: attr_cd={attr.AttrCd}, source_id={attr.SourceId}, source_label={attr.SourceLabel}");

            // Step 1: cl_product_attr .source_id+source_label
            // とattr_source_map .source_attr_id+source_attr_nm 一致場合、g_list_item_id を検索
            var gListItemId = await _attrSourceMapRepository.FindBySourceDataAsync(attr.SourceId, attr.SourceLabel);
            if (gListItemId == null)
            {
                Logger.Info($"INFO: attr_source_map に一致するレコードが見つかりません (source_id={attr.SourceId}, source_label={attr.SourceLabel})");
                return;
            }

            // Step 2: m_list_item_g で g_list_item_id を検索
            var listItem = await _mlistItemGRepo.GetByListItemIdAsync(gListItemId.Value);
            if (listItem == null)
            {
                Logger.Info($"INFO: m_list_item_g に一致する g_list_item_id={gListItemId.Value} のレコードが見つかりません");
                return;
            }

            // Step 3: cl_product_attr に value_cd, value_text, g_list_item_id を設定
            attr.ValueCd = listItem.GItemCd;
            attr.ValueText = listItem.GItemLabel;
            attr.GListItemId = gListItemId.Value;

            // Step 4: 更新
            await _productAttrRepo.UpdateProductAttrAsync(attr);

            Logger.Info($"LIST型処理完了: value_cd={listItem.GItemCd}, value_text={listItem.GItemLabel}, g_list_item_id={gListItemId.Value}");
        }
    }
}