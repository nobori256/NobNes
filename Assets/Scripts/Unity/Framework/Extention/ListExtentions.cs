using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// List拡張メソッド
/// </summary>
public static class ListExtensitons
{
	/// <summary>
	/// Adds
	/// 指定要素の追加
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="list"></param>
	/// <param name="removes"></param>
	public static void Adds<T>(this List<T> list, IEnumerable<T> items)
	{
		foreach (var item in items)
		{
			list.Add(item);
		}
	}

	/// <summary>
	/// Removes
	/// 指定要素の削除
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="list"></param>
	/// <param name="removes"></param>
	public static bool Removes<T>(this List<T> list, IEnumerable<T> items)
	{
		//list.RemoveAll(item => (items.Contains(item)));
		bool removed_all = true;
		foreach (var item in items)
		{
			removed_all &= list.Remove(item);
		}
		return removed_all;
	}
}
