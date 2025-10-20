using ProductDataIngestion.Models;
using ProductDataIngestion.Repositories;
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
            IMListItemGRepository mlistItemGRepo)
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
        }

        public async Task InitializeAsync()
        {
            Console.WriteLine("正在加载缓存...");
            await Task.WhenAll(
                Task.Run(async () =>
                {
                    var items = await _definitionRepo.GetAllAttrDefinitionAsync();
                    _definitionCache = items.ToDictionary(i => i.AttrCd);
                }),
                Task.Run(async () =>
                {
                    var items = await _policyRepo.GetAllAsync();
                    _policyCache = items.ToDictionary(i => i.AttrCd);
                }),
                Task.Run(async () =>
                {
                    var items = await _refTableMapRepo.GetAllAsync();
                    _refTableMapCache = items.ToDictionary(i => i.AttrCd);
                })
            );
            Console.WriteLine("缓存加载完成！");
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

        // 属性を一つずつクレンジング
        private async Task ProcessSingleAttributeAsync(ClProductAttr attr)
        {
            // 定義とポリシーをキャッシュから取得
            if (!_definitionCache.TryGetValue(attr.AttrCd, out var definition) ||
                !_policyCache.TryGetValue(attr.AttrCd, out var policy))
            {
                Console.WriteLine($"警告: 項目コード '{attr.AttrCd}' の定義またはポリシーが見つかりません。処理をスキップします。");
                return;
            }

            switch (policy.DataType)
            {
                case "REF":
                    await HandleRefTypeAsync(attr, definition, policy);
                    break;
                case "LIST":
                    // await HandleListTypeAsync(attr, definition, policy);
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
            // 参照マスタ対応マップをキャッシュから取得
            if (!_refTableMapCache.TryGetValue(attr.AttrCd, out var refMap))
            {
                Console.WriteLine($"警告: 項目コード '{attr.AttrCd}' の定義またはポリシーが見つかりません。処理をスキップします。");
                return;
            }

            string? finalValueCd = null;
            string? finalValueText = null;

            switch (refMap.Hop1Table)
            {
                case "brand_source_map":
                    // ステップ1:cl_product_attr.source_id + source_label と
                    // brand_source_map.source_brand_id + source_brand_nm一致
                    var GBrandId = await _brandSourceMapRepo.FindBySourceDataAsync(attr.SourceId, attr.SourceLabel);
                    if (GBrandId != null)
                    {
                        // ステップ2: ステップ1で取得した g_brand_id を使って、m_brand_gを検索し、最終的な値を取得
                        var finalBrand = await _mBrandGRepo.GetByIdAsync(GBrandId.Value);
                        if (finalBrand != null)
                        {
                            finalValueCd = finalBrand.GBrandCd;
                            finalValueText = finalBrand.GBrandNm;
                        }
                    }
                    break;

                case "attr_source_map":
                    // ステップ1:cl_product_attr.source_id + source_label と
                    // attr_source_map.source_attr_id + source_attr_nm一致
                    var GListItemId = await _attrSourceMapRepository.FindBySourceDataAsync(attr.SourceId, attr.SourceLabel);
                    if (GListItemId != null )
                    {
                        // ステップ2: ステップ1で取得した g_list_item_id を使って、m_list_item_g を検索し、最終的な値を取得
                        var finalGListItem = await _mlistItemGRepo.GetByListItemIdAsync(GListItemId.Value);
                        if (finalGListItem != null)
                        {
                            finalValueCd = finalGListItem.GItemCd;
                            finalValueText = finalGListItem.GItemLabel;
                        }
                    }
                    break;

                case "m_company":
                    // cl_product_attr.source_id と m_company.group_company_cd一致
                    var company = await _companyRepo.FindBySourceDataAsync(attr.SourceId);
                    if (company != null)
                    {
                        finalValueCd = company.GroupCompanyCd;
                    }
                    break;

                case "category_source_map":
                    // ステップ1:cl_product_attr.source_id と category_source_map.source_category_1_id/2_id/3_id 一致
                    var GCategoryId = await _categorySourceMapRepo.FindByCategoryAsync(attr.AttrCd, attr.SourceId);
                    if (GCategoryId != null)
                    {
                        // ステップ2: ステップ1で取得した g_category_id を使って、m_category_gを検索し、最終的な値を取得
                        var finalCategory = await _mCategoryGRepo.GetByIdAsync(GCategoryId.Value);
                        if (finalCategory != null)
                        {
                            finalValueCd = finalCategory.GCategoryCd;
                            finalValueText = finalCategory.GCategoryNm;
                        }
                    }
                    break;

                    //     // ... 他のテーブルの処理 ...
            }
            // 会社の場合？
            if (finalValueCd != null || finalValueText != null)
            {
                attr.ValueCd = finalValueCd;
                attr.ValueText = finalValueText;
                // 初回登録の場合は、両方を現在時刻に設定する
                if (attr.CreatedAt == null)
                {
                    attr.CreatedAt = DateTime.UtcNow;
                    attr.UpdatedAt = attr.CreatedAt;
                    Console.WriteLine($"INFO: 初回登録 -> cre_at, upd_at を {attr.CreatedAt} に設定しました (attr_cd={attr.AttrCd})");
                }
                else
                {
                    // 登録時間が存在する場合は、更新のみ行う
                    attr.UpdatedAt = DateTime.UtcNow;
                    Console.WriteLine($"INFO: 更新 -> upd_at を {attr.UpdatedAt} に更新しました (attr_cd={attr.AttrCd})");
                }
                await _productAttrRepo.UpdateProductAttrAsync(attr);
            }
        }
    }
}