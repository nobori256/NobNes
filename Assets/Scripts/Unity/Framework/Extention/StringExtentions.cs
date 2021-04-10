using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

/// <summary>
/// String拡張メソッド
/// </summary>
public static partial class StringExtentions
{
	/// <summary>
	/// 文字列のストリーム化
	/// </summary>
	/// <param name="self"></param>
	/// <returns></returns>
	public static MemoryStream toStream(this string self)
	{
		//return new MemoryStream(System.Text.Encoding.Unicode.GetBytes(self));
		return self.toStream(new System.Text.UTF8Encoding());
	}

	/// <summary>
	/// 文字列のストリーム化
	/// </summary>
	/// <param name="self"></param>
	/// <returns></returns>
	public static MemoryStream toStream(this string self, System.Text.Encoding encoding)
	{
		return new MemoryStream(encoding.GetBytes(self));
	}
}

/// <summary>
/// MemoryStream拡張メソッド
/// </summary>
public static partial class MemoryStreamExtentions
{
	/// <summary>
	/// 文字列化
	/// </summary>
	public static string toString(this MemoryStream self)
	{
		return self.toString(new System.Text.UTF8Encoding());
    }

	/// <summary>
	/// 文字列化
	/// </summary>
	public static string toString(this MemoryStream self, System.Text.Encoding encoding)
	{
		return encoding.GetString(self.ToArray());
	}
}

