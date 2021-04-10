using System;

/// <summary>
/// Object拡張メソッド
/// </summary>
public static class ObjectExtentions
{
	/// <summary>
	/// isNull
	/// </summary>
	/// <param name="obj"></param>
	/// <returns></returns>
	public static bool isNull(this System.Object obj)
	{
		if (obj is UnityEngine.Object)
		{
			if ((UnityEngine.Object)obj != null)
			{
				// 元気なUnityオブジェクト
				return true;
			}
			else
			{
				// 死んだフリしているUnityオブジェクト
				return false;
			}
		}
		else
		{
			if (obj != null)
			{
				// 普通のnullでないオブジェクト
				return true;
			}
			else
			{
				// ガチnull
				return false;
			}
		}
	}
}

