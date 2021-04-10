using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using goe.framework.util;

namespace goe.framework.resource
{
	/// <summary>
	/// リソースマネージャ
	/// UnityEngine.Resourcesをラップします
	/// </summary>
	public class ResourceManager
	{
		/// <summary>
		/// 常駐リソース
		/// </summary>
		//private static Dictionary<string, Object> _residentResources = new Dictionary<string, Object>();

		/// <summary>
		/// 通常リソース
		/// </summary>
		private static Dictionary<string, Object> _resources = new Dictionary<string, Object>();

		/// <summary>
		/// クリア
		/// </summary>
		public static void Clear()
		{
			//foreach (var resource in _resources)
			//{
			//	UnloadAsset(resource.Value);
			//}
			_resources.Clear();
		}

		/// <summary>
		/// 準備
		/// </summary>
		/// <param name="prefabPath"></param>
		/// <param name="parent"></param>
		/// <returns></returns>
		public static Object loadIfNotCache(string resourcePath)
		{
			Object resource = null;
			if (!_resources.TryGetValue(resourcePath, out resource))
			{
				resource = Load<Object>(resourcePath);
				Debug.Assert(resource != null);
				_resources[resourcePath] = resource;
			}
			return resource;
		}

		/// <summary>
		/// 準備
		/// </summary>
		/// <param name="prefabPath"></param>
		/// <param name="parent"></param>
		/// <returns></returns>
		public static void Prepare(string resourcePath)
		{
			loadIfNotCache(resourcePath);
        }

		/// <summary>
		/// Instanciate
		/// </summary>
		/// <param name="prefabPath"></param>
		/// <param name="parent"></param>
		/// <returns></returns>
		public static GameObject Instanciate(string resourcePath, GameObject parent)
		{
			Object resource = loadIfNotCache(resourcePath);
			var clone = ((GameObject)resource).Clone(parent);
			var rectTransform = clone.GetComponent<RectTransform>();
			if (rectTransform != null)
			{
				rectTransform.sizeDelta = ((GameObject)resource).GetComponent<RectTransform>().sizeDelta;
				rectTransform.anchoredPosition = ((GameObject)resource).GetComponent<RectTransform>().anchoredPosition;
			}
			return clone;
		}

		/// <summary>
		/// Instanciate
		/// </summary>
		/// <typeparam name="T"></typeparam>
		/// <param name="prefabPath"></param>
		/// <param name="parent"></param>
		/// <returns></returns>
		public static T Instanciate<T>(string resourcePath, GameObject parent)
			where T : Component
		{
			var clone = Instanciate(resourcePath, parent);
			return clone.GetComponent<T>();
		}

		/// <summary>
		/// ロード
		/// </summary>
		/// <returns></returns>
		public static T Load<T>(string path)
			where T : Object
		{
			//Debug.Log("ResourceManager.Load(" + path + ") START");
			var instance = Resources.Load<T>(path);
			Debug.Assert(instance != null);
			//Debug.Log("ResourceManager.Load() END");
			return instance;
        }

		/// <summary>
		/// 非同期ロード
		/// </summary>
		public static ResourceRequest LoadAsync<T>(string path)
			where T : Object
		{
			Debug.Log("ResourceManager.LoadAsync() START");
			var request =  Resources.LoadAsync<T>(path);
			Debug.Log("ResourceManager.LoadAsync() END");
			return request;
        }

		/// <summary>
		/// アセットのアンロード
		/// </summary>
		public static void UnloadAsset(Object obj)
		{
			Debug.Log("ResourceManager.UnloadAsset() START");
			Resources.UnloadAsset(obj);
			Debug.Log("ResourceManager.UnloadAsset() END");
		}

		/// <summary>
		/// 不使用アセットのアンロード
		/// </summary>
		public static AsyncOperation UnloadUnusedAssets(Object obj)
		{
			Debug.Log("ResourceManager.UnloadUnusedAssets() START");
			var asyncOperation = Resources.UnloadUnusedAssets();
			Debug.Log("ResourceManager.UnloadUnusedAssets() END");
			return asyncOperation;
        }
	}
}
