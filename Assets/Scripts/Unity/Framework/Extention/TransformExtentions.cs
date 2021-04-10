using System.Collections;
using UnityEngine;

#pragma warning disable 0252

/**
	* @brief Transform
*/
public static class TransformExtentions
{
	/**
	* @brief 子を削除します
	*/
	public static void DestroyChildren(this Transform transform)
	{
		for (int i = transform.childCount - 1; i >= 0; --i)
		{
			GameObject.DestroyImmediate(transform.GetChild(i).gameObject);
		}
	}


	/**
	* @brief レイヤーを設定します
	*/
	public static void SetLayer(this Transform transform, int layer)
	{
		foreach (var trans in transform.gameObject.GetComponentsInChildren<Transform>())
		{
			trans.gameObject.layer = layer;
			SetLayer(trans, layer);
		}
	}


	/**
	* @brief 座標を設定します
	*/
	public static void SetWorldPosX(this Transform transform, float x)
	{
		transform.position = new Vector3(x, transform.position.y, transform.position.z);
	}
	public static void SetWorldPosY(this Transform transform, float y)
	{
		transform.position = new Vector3(transform.position.x, y, transform.position.z);
	}
	public static void SetWorldPosZ(this Transform transform, float z)
	{
		transform.position = new Vector3(transform.position.x, transform.position.y, z);
	}
	public static void SetWorldPosXY(this Transform transform, float x, float y)
	{
		transform.position = new Vector3(x, y, transform.position.z);
	}
	public static void SetWorldPosXZ(this Transform transform, float x, float z)
	{
		transform.position = new Vector3(x, transform.position.y, z);
	}


	/**
	* @brief 座標を設定します
	*/
	public static void SetLocalPosX(this Transform transform, float x)
	{
		transform.localPosition = new Vector3(x, transform.localPosition.y, transform.localPosition.z);
	}
	public static void SetLocalPosY(this Transform transform, float y)
	{
		transform.localPosition = new Vector3(transform.localPosition.x, y, transform.localPosition.z);
	}
	public static void SetLocalPosZ(this Transform transform, float z)
	{
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, z);
	}
	public static void SetPosX(this Transform transform, float x)
	{
		transform.localPosition = new Vector3(x, transform.localPosition.y, transform.localPosition.z);
	}
	public static void SetPosY(this Transform transform, float y)
	{
		transform.localPosition = new Vector3(transform.localPosition.x, y, transform.localPosition.z);
	}
	public static void SetPosZ(this Transform transform, float z)
	{
		transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, z);
	}
	public static void SetPosXY(this Transform transform, float x, float y)
	{
		transform.localPosition = new Vector3(x, y, transform.localPosition.z);
	}
	public static void SetPosXZ(this Transform transform, float x, float z)
	{
		transform.localPosition = new Vector3(x, transform.localPosition.y, z);
	}

	public static void SetRelativePosZ(this Transform transform, Transform baseTransform, float offset)
	{
		transform.SetPosZ(baseTransform.position.z);
		transform.SetLocalPosZ(transform.localPosition.z + offset);
	}



	/**
	* @brief スケールを設定します
	*/
	public static void SetScaleX(this Transform transform, float x)
	{
		transform.localScale = new Vector3(x, transform.localScale.y, transform.localScale.z);
	}
	public static void SetScaleY(this Transform transform, float y)
	{
		transform.localScale = new Vector3(transform.localScale.x, y, transform.localScale.z);
	}
	public static void SetScaleZ(this Transform transform, float z)
	{
		transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y, z);
	}
	public static void SetScaleXY(this Transform transform, float x, float y)
	{
		transform.localScale = new Vector3(x, y, transform.localScale.z);
	}
	public static void SetScaleXZ(this Transform transform, float x, float z)
	{
		transform.localScale = new Vector3(x, transform.localScale.y, z);
	}
}
