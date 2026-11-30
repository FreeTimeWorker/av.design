using System.Collections.Generic;

namespace Av.SelectTree.Search;

/// <summary>
/// 可替换的树检索服务（契约 Document/Av.SelectTree.md §3.3，§18#5 定稿 = 派生+匹配双接口）。
/// 派生与匹配由面板默认实现（AvDefaultSelectTreeSearchProvider：原文/全拼/简拼 + 附带数据列，
/// 子串 Contains 不区分大小写）；使用方注入本接口即可覆盖默认规则，
/// 例如"附带列精确 + 名称列拼音包含"、"仅某些列参与"等个性化筛选。
/// </summary>
public interface IAvSelectTreeSearchProvider
{
    /// <summary>派生单数据对象的检索串集合（默认：参与列原文 / 全拼串 / 简拼串，见 §3.2）。</summary>
    IReadOnlyList<string> Derive(object data);

    /// <summary>判断命中（默认：检索串任一包含关键字，IgnoreCase）。</summary>
    bool IsMatch(object data, string keyword);
}
