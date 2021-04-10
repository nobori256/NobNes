using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// UnityAction拡張メソッド
/// </summary>
public static class UnityActionExtentions
{
	/// <summary>
	/// 
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="action"></param>
	/// <param name="arg1"></param>
	public static void 実行<T>(this UnityAction<T> action, T arg0)
	{
		if (実行可能確認(action.Target))
		{
			action(arg0);
		}
		else
		{
			Debug.Log("action's target is null");
		}
	}

	/// <summary>
	/// 
	/// </summary>
	/// <returns></returns>
	public static bool 実行可能確認(System.Object target)
	{
		return !target.isNull();
	}

}