using UnityEngine;
using System;
using System.Collections;

public static partial class DateTimeExtentions
{
	// UNIX基準時刻
	private static DateTime UNIX_EPOCH = new DateTime(1970, 1, 1, 0, 0, 0, 0);

	/// <summary>
	/// UNIX時刻に変換する
	/// </summary>
	/// <param name="targetTime"></param>
	/// <returns></returns>
	public static long ToUnixTime(this DateTime dateTime)
	{
		dateTime = dateTime.ToUniversalTime();

		// UNIXエポックからの経過時間を取得
		TimeSpan elapsedTime = dateTime - UNIX_EPOCH;

		// 経過秒数に変換
		return (long)elapsedTime.TotalSeconds;
	}

	/// <summary>
	/// 指定フォーマットに基づき文字列をDateTimeに変換する
	/// </summary>
	/// <param name=""></param>
	/// <returns></returns>
	public static DateTime ToDateTime(this string self)
	{
		string format = "yyyyMMddHHmmss";
		var dateTime = DateTime.ParseExact("20" + self, format, null);
		return dateTime;
	}
	
}
