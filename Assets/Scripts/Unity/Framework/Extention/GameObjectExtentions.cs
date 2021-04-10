using System.Collections;
using UnityEngine;
using goe.framework.util;
using goe.framework.resource;
#pragma warning disable 0252

/// <summary>
/// GameObjectExtentions
/// </summary>
public static partial class GameObjectExtentions
{
	/// <summary>
	/// 子を削除します
	/// </summary>
	/// <param name="gameObject"></param>
	public static void DestroyChildren(this GameObject gameObject)
	{
		for (int i = gameObject.transform.childCount - 1; i >= 0; --i)
		{
			GameObject.DestroyImmediate(gameObject.transform.GetChild(i).gameObject);
		}
	}

	/// <summary>
	/// リソースから読み込みゲームオブジェクトを作成しコンポーネントを返します
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="gameObject"></param>
	/// <param name="path"></param>
	/// <param name="parent"></param>
	/// <returns></returns>
	public static T Load<T>(this GameObject gameObject, string path, GameObject parent) where T : MonoBehaviour
	{
		var obj = gameObject.Load(path, parent);

		if (obj != null)
		{
			return obj.GetComponent<T>();
		}
		return null;
	}

	/// <summary>
	/// リソースから読み込みゲームオブジェクトを作成します
	/// </summary>
	/// <param name="gameObject"></param>
	/// <param name="path"></param>
	/// <param name="parent"></param>
	/// <returns></returns>
	public static GameObject Load(this GameObject gameObject, string path, GameObject parent)
	{
		var prefab = ResourceManager.Load<GameObject>(path);
		if (prefab != null)
		{
			return prefab.Clone(parent);
		}
		return null;
	}

	/// <summary>
	/// クローンを作成します
	/// </summary>
	/// <param name="gameObject"></param>
	/// <param name="parent"></param>
	/// <returns></returns>
	public static GameObject Clone(this GameObject gameObject, GameObject parent)
	{
		return gameObject.Clone(parent, gameObject.transform.localPosition, gameObject.transform.localRotation, gameObject.transform.localScale);
	}
	public static GameObject Clone(this GameObject gameObject, GameObject parent, Vector3 localPosition)
	{
		return gameObject.Clone(parent, localPosition, gameObject.transform.localRotation, gameObject.transform.localScale);
	}

	public static GameObject Clone(this GameObject gameObject, GameObject parent, Vector3 localPosition, Quaternion localRotation, Vector3 localScale)
	{
		var obj = (GameObject)UnityEngine.Object.Instantiate(gameObject);
		if (parent != null)
		{
			//			obj.transform.parent = parent.transform;
			obj.transform.SetParent(parent.transform);
		}
		obj.transform.localPosition = localPosition;
		obj.transform.localRotation = localRotation;

		if(parent != null)
		{
			var trs0 = parent.GetComponent<RectTransform>();
			var trs1 = obj.GetComponent<RectTransform>();
			if ((trs0 != null) && (trs1 != null))
			{
				trs1.sizeDelta = trs0.sizeDelta;
			}
		}
	
		//		if( localScale != null )
		obj.transform.localScale = localScale;

		return obj;
	}

	public static GameObject CloneEx(this GameObject gameObject, GameObject parent, Vector3 localPosition, Quaternion localRotation)
	{
		var obj = (GameObject)UnityEngine.Object.Instantiate(gameObject);

		if (parent != null)
		{
			//			obj.transform.parent = parent.transform;
			obj.transform.SetParent(parent.transform);
		}
		obj.transform.localPosition = localPosition;
		obj.transform.localRotation = localRotation;
		return obj;
	}


	/// <summary>
	/// レイヤーを設定します
	/// </summary>
	/// <param name="gameObject"></param>
	/// <param name="layer"></param>
	public static void SetLayer(this GameObject gameObject, int layer)
	{
		foreach (var transform in gameObject.GetComponentsInChildren<Transform>())
		{
			transform.gameObject.layer = layer;
		}
	}
}

/// <summary>
/// GameObject ---ゲームオブジェクト生成拡張---
/// </summary>
public static partial class GameObjectExtentions
{
	/// <summary>
	/// 空のゲームオブジェクト生成
	/// </summary>
	/// <param name="setlf"></param>
	/// <param name="parent"></param>
	/// <param name="name"></param>
	/// <returns></returns>
	public static GameObject createEmptyGameObject(this GameObject self, string name)
	{
		//var instance = new GameObject(name);
		var instance = goe.framework.resource.ResourceManager.Instanciate("Prefabs/Empty", self);
		Debug.Assert(instance != null);
		instance.name = name;
		return instance;
	}

	/// <summary>
	/// アンカー用ゲームオブジェクトの生成
	/// </summary>
	/// <param name="setlf"></param>
	/// <param name="parent"></param>
	/// <param name="name"></param>
	/// <returns></returns>
	public static GameObject createAnchor(this GameObject self, string name)
	{
		var instance = createEmptyGameObject(self, name);
		return instance;
	}

	/// <summary>
	/// アンカー用ゲームオブジェクトの生成
	/// </summary>
	/// <param name="setlf"></param>
	/// <param name="parent"></param>
	/// <param name="name"></param>
	/// <returns></returns>
	public static GameObject createFullRegion(this GameObject self, string name)
	{
		var instance = goe.framework.resource.ResourceManager.Instanciate("Prefabs/FullRegion", self);
		Debug.Assert(instance != null);
		instance.name = name;
		return instance;
	}

	public static GameObject setLocalPosition(this GameObject self, Vector3 localPosition)
	{
		self.transform.localPosition = localPosition;
		return self;
	}
	public static GameObject setlocalRotation(this GameObject self, Quaternion localRotation)
	{
		self.transform.localRotation = localRotation;
		return self;
	}
	public static GameObject setlocalScale(this GameObject self, Vector3 localScale)
	{
		self.transform.localScale = localScale;
		return self;
	}

}
