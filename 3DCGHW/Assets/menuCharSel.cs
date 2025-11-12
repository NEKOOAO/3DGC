using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class menuCharSel: MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{   
    [Header("Hover Rotate")]
    public Vector3 axis = Vector3.up;   // 旋轉軸
    public float rotateSpeed = 90f;     // 目標角速度 (deg/sec)
    public bool smoothStop = true;      // 滑出時是否平滑停下
    public float accel = 720f;          // 加速度 (deg/sec^2)

    [Header("Click Effects")]
    public ParticleSystem[] effects;    // 點擊要啟動的粒子
    public ParticleSystem[] others;


    [SerializeField] public CharacterType type;
    private bool _hovered;
    private float _curSpeed;

    void Update()
    {
        float target = _hovered ? rotateSpeed : 0f;
        if (smoothStop)
            _curSpeed = Mathf.MoveTowards(_curSpeed, target, accel * Time.deltaTime);
        else
            _curSpeed = target;

        if (Mathf.Abs(_curSpeed) > 0.01f && _hovered)
            transform.Rotate(axis, _curSpeed * Time.deltaTime, Space.World);
        else if (!_hovered)
        {
            transform.rotation = Quaternion.Euler(new Vector3(0,180,0));
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => _hovered = true;
    public void OnPointerExit(PointerEventData eventData)  => _hovered = false;

    public void OnPointerClick(PointerEventData eventData)
    {
        GameSettings.SelectedCharacter = type;
        foreach (var ps in effects)
        {
            if (!ps) continue;
            ps.gameObject.SetActive(true); // 若一開始是停用物件
            ps.Play(true);
        }
        foreach (var ps in others)
        {
            if (!ps) continue;
            ps.gameObject.SetActive(false); // 若一開始是停用物件
            ps.Play(false);
        }
    }
}
