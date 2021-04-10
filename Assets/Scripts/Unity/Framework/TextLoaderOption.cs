using System;
using System.Collections.Generic;

namespace goe.framework.util
{
	/// <summary>
	/// Text loader option.
	/// </summary>
	public class TextLoaderOption
	{
		/// <summary>
		/// Gets or sets a value indicating whether this <see cref="TextLoaderOption"/> only read write.
		/// </summary>
		/// <value>
		/// <c>true</c> if only read write; otherwise, <c>false</c>.
		/// </value>
		public bool OnlyReadWrite { get; set; }

		/// <summary>
		/// Gets or sets the converter map.
		/// </summary>
		/// <value>
		/// The converter map.
		/// </value>
		public IDictionary<string, Func<string, object>> ConverterMap { get; set; }

		/// <summary>
		/// Initializes a new instance of the <see cref="TextLoaderOption"/> class.
		/// </summary>
		public TextLoaderOption()
		{
			this.OnlyReadWrite = false;
			this.ConverterMap = null;
		}
	}
}