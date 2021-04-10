using System.Collections;
using UnityEngine;

#pragma warning disable 0252

/// <summary>
/// MonoBehaviourExtentions
/// </summary>
public static class MonoBehaviourExtentions
{
	//================================================
	//	@brief	有効化
	//	@note	
	//================================================
	public static void Enable(this MonoBehaviour monoBehaviour)
	{
		if (!monoBehaviour.gameObject.activeSelf)
		{
			monoBehaviour.gameObject.SetActive(true);
		}
	}

	//================================================
	//	@brief	無効化
	//	@note	
	//================================================
	public static void Disable(this MonoBehaviour monoBehaviour)
	{
		if (monoBehaviour.gameObject.activeSelf)
		{
			monoBehaviour.gameObject.SetActive(false);
		}
	}

	/**
	* @brief コルーチンを開始しします
	*/
	public static Coroutine BeginCoroutine(this MonoBehaviour monoBehaviour, IEnumerator routine)
	{
		MonoBehaviour mono = routine.Current as MonoBehaviour;

		if (mono == null)
		{
			Debug.Log("Coroutine can not start!");
			return null;
		}
		return mono.StartCoroutine(routine);
	}


	/**
	* @brief コルーチンを開始し終了を待ちます
	*/
	public static IEnumerator BeginCoroutineWait(this MonoBehaviour monoBehaviour, IEnumerator routine)
	{
		yield return monoBehaviour.BeginCoroutine(routine);
	}

}
