using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using goe.framework.resource;

namespace goe.framework.util
{
	/// <summary>
	/// Text loader.
	/// </summary>
	public class TextLoader
	{
		/// <summary>
		/// Separator type.
		/// </summary>
		public enum SeparatorType
		{
			comma,
			tab,
			slash,
		}

		/// <summary>
		/// Gets or sets the separtor.
		/// </summary>
		/// <value>
		/// The separtor.
		/// </value>
		private SeparatorType Separator { get; set; }

		/// <summary>
		/// Gets or sets the text loader option.
		/// </summary>
		/// <value>
		/// The text loader option.
		/// </value>
		public TextLoaderOption textLoaderOption { get; set; }

		/// <summary>
		/// Gets or sets the property name map.
		/// </summary>
		/// <value>
		/// The property name map.
		/// </value>
		public IDictionary<string, string> PropertyNameMap { get; set; }

		/// <summary>
		/// Initializes a new instance of the <see cref="TextLoader"/> class.
		/// </summary>
		public TextLoader()
		{
			this.Separator = SeparatorType.comma;
			this.textLoaderOption = new TextLoaderOption();
			this.PropertyNameMap = new Dictionary<string, string>();
		}

		/// <summary>
		/// Reads the csv file.
		/// </summary>
		/// <returns>
		/// The csv file.
		/// </returns>
		/// <param name='fileName'>
		/// File name.
		/// </param>
		/// <typeparam name='T'>
		/// The 1st type parameter.
		/// </typeparam>
		public List<T> ReadCsvFile<T>(string fileName)
			where T : new()
		{
			this.Separator = SeparatorType.comma;
			return this.ReadText<T>(fileName);
		}

        public List<T> ReadCsvFile<T>(string fileName, SeparatorType separatorType)
            where T : new()
        {
            this.Separator = separatorType;
            return this.ReadText<T>(fileName);
        }
		/// <summary>
		/// Reads the tab file.
		/// </summary>
		/// <returns>
		/// The tab file.
		/// </returns>
		/// <param name='fileName'>
		/// File name.
		/// </param>
		/// <typeparam name='T'>
		/// The 1st type parameter.
		/// </typeparam>
		public List<T> ReadTabFile<T>(string fileName)
			where T : new()

		{
			this.Separator = SeparatorType.tab;
			return this.ReadText<T>(fileName);
		}

		/// <summary>
		/// Read the specified stream.
		/// </summary>
		/// <param name='stream'>
		/// Stream.
		/// </param>
		/// <typeparam name='T'>
		/// The 1st type parameter.
		/// </typeparam>
		private List<T> ReadText<T>(string fileName)
			where T : new()
		{
			// create return variable
			List<T> list = new List<T>();

			// read file
			TextAsset ta = ResourceManager.Load<TextAsset>("Text/" + fileName);
			using (MemoryStream ms = new MemoryStream(ta.bytes))
			{
				TextReader tr = new StreamReader(ms, Encoding.GetEncoding("UTF-8"));

				string line;
				var type = typeof(T);

				// read first line
				line = tr.ReadLine();
				string[] parameterNames = line.Split(this.getSeparatorChar());
				PropertyInfo[] properties = type.GetProperties();

				// get property name
				bool enable = false;
				PropertyInfo[] propertyInfoes = new PropertyInfo[parameterNames.Length];
				for (int i = 0; i < parameterNames.Length; i++)
				{
					string name = this.getPropertyName(parameterNames[i]);
					var property = properties.FirstOrDefault(x => string.Equals(x.Name, name));
					if (property != null)
					{
						if ((!property.CanWrite)
							|| (this.textLoaderOption.OnlyReadWrite && !property.CanRead))
							property = null;
					}
					enable |= (property != null);
					propertyInfoes[i] = property;
				}
				if (!enable)
					return list;

				// read all data
				while ((line = tr.ReadLine()) != null)
				{
					string[] parameters = line.Split(this.getSeparatorChar());
					int lineLength = Math.Min(propertyInfoes.Length, parameters.Length);

					T obj = new T();
					for (int i = 0; i < lineLength; i++)
					{
						string parameter = parameters[i].Replace("\\n", "\n");
						PropertyInfo property = propertyInfoes[i];
						if (property == null)
							continue;
						Func<string, object> converter = this.getDecoder(property.Name);
						if (parameter.Length != 0)
						{
							if (converter != null)
							{
								property.SetValue(obj, converter(parameter), null);
							}
							else
							{
								var convertType = property.PropertyType;
								//Debug.Log(convertType);
//#if UNITY_IOS
								if (convertType == typeof(string))
								{
									string value = parameter;
									property.SetValue(obj, value, null);
								}
								else if (convertType == typeof(float))
								{
									float value = float.Parse(parameter);
									property.SetValue(obj, value, null);
								}
								else if (convertType == typeof(double))
								{
									double value = double.Parse(parameter);
									property.SetValue(obj, value, null);
								}
								else
								{
									int value = int.Parse(parameter);
									property.SetValue(obj, value, null);
								}
//#endif
//								var value = TypeDescriptor.GetConverter(convertType).ConvertFrom(parameter);
//								Debug.Log(" 1");
//								property.SetValue(obj, value, null);
//								Debug.Log(" 2");
							}
						}
						else
						{
							if (typeof(string).Equals(property.PropertyType))
								property.SetValue(obj, "", null);
							//Debug.Log("null");
						}
					}
					list.Add(obj);
				}
			}
			ResourceManager.UnloadAsset(ta);
			return list;
		}

		/// <summary>
		/// Gets the decoder.
		/// </summary>
		/// <returns>
		/// The decoder.
		/// </returns>
		/// <param name='name'>
		/// Name.
		/// </param>
		private Func<string, object> getDecoder(string name)
		{
			if (this.textLoaderOption.ConverterMap != null
				&& this.textLoaderOption.ConverterMap.ContainsKey(name))
				return this.textLoaderOption.ConverterMap[name];
			else
				return null;
		}

		/// <summary>
		/// Gets the name of the property.
		/// </summary>
		/// <returns>
		/// The property name.
		/// </returns>
		/// <param name='name'>
		/// Name.
		/// </param>
		private string getPropertyName(string name)
		{
			if (this.PropertyNameMap != null && this.PropertyNameMap.ContainsKey(name))
				return this.PropertyNameMap[name];
			else
				return name;
		}

		/// <summary>
		/// Gets the separator char.
		/// </summary>
		/// <returns>
		/// The separator char.
		/// </returns>
		private char getSeparatorChar()
		{
			char separator;
			switch (this.Separator)
			{
				case SeparatorType.comma:
					separator = ',';
					break;
				case SeparatorType.tab:
					separator = '\t';
					break;
                case SeparatorType.slash:
                    separator = '/';
                    break;
				default:
					separator = ',';
					break;
			}
			return separator;
		}

	}
}