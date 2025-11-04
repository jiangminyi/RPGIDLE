//------------------------------------------------------------
// Game Framework
// Copyright © 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
// Feedback: mailto:ellan@gameframework.cn
//------------------------------------------------------------

using GameFramework.DataTable;
using GameFramework.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityGameFramework.Runtime;
using DG.Tweening;

namespace StarForce
{
    public enum PopupType
    {
        None,
        MinToMax,
        MaxToMin,
        LeftToRight,
        RightToLeft,
        TopToBottom,
        BottomToTop
    }

    public static class UIExtension
    {
        public static IEnumerator FadeToAlpha(this CanvasGroup canvasGroup, float alpha, float duration)
        {
            float time = 0f;
            float originalAlpha = canvasGroup.alpha;
            while (time < duration)
            {
                time += Time.deltaTime;
                canvasGroup.alpha = Mathf.Lerp(originalAlpha, alpha, time / duration);
                yield return new WaitForEndOfFrame();
            }

            canvasGroup.alpha = alpha;
        }

        public static IEnumerator SmoothValue(this Slider slider, float value, float duration)
        {
            float time = 0f;
            float originalValue = slider.value;
            while (time < duration)
            {
                time += Time.deltaTime;
                slider.value = Mathf.Lerp(originalValue, value, time / duration);
                yield return new WaitForEndOfFrame();
            }

            slider.value = value;
        }

        public static bool HasUIForm(this UIComponent uiComponent, UIFormId uiFormId, string uiGroupName = null)
        {
            return uiComponent.HasUIForm((int)uiFormId, uiGroupName);
        }

        public static bool HasUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            IDataTable<DRUIForm> dtUIForm = GameEntry.DataTable.GetDataTable<DRUIForm>();
            DRUIForm drUIForm = dtUIForm.GetDataRow(uiFormId);
            if (drUIForm == null)
            {
                return false;
            }

            string assetName = AssetUtility.GetUIFormAsset(drUIForm.AssetName);
            if (string.IsNullOrEmpty(uiGroupName))
            {
                return uiComponent.HasUIForm(assetName);
            }

            IUIGroup uiGroup = uiComponent.GetUIGroup(uiGroupName);
            if (uiGroup == null)
            {
                return false;
            }

            return uiGroup.HasUIForm(assetName);
        }

        public static UGuiForm GetUIForm(this UIComponent uiComponent, UIFormId uiFormId, string uiGroupName = null)
        {
            return uiComponent.GetUIForm((int)uiFormId, uiGroupName);
        }

        public static UGuiForm GetUIForm(this UIComponent uiComponent, int uiFormId, string uiGroupName = null)
        {
            IDataTable<DRUIForm> dtUIForm = GameEntry.DataTable.GetDataTable<DRUIForm>();
            DRUIForm drUIForm = dtUIForm.GetDataRow(uiFormId);
            if (drUIForm == null)
            {
                return null;
            }

            string assetName = AssetUtility.GetUIFormAsset(drUIForm.AssetName);
            UIForm uiForm = null;
            if (string.IsNullOrEmpty(uiGroupName))
            {
                uiForm = uiComponent.GetUIForm(assetName);
                if (uiForm == null)
                {
                    return null;
                }

                return (UGuiForm)uiForm.Logic;
            }

            IUIGroup uiGroup = uiComponent.GetUIGroup(uiGroupName);
            if (uiGroup == null)
            {
                return null;
            }

            uiForm = (UIForm)uiGroup.GetUIForm(assetName);
            if (uiForm == null)
            {
                return null;
            }

            return (UGuiForm)uiForm.Logic;
        }

        public static void CloseUIForm(this UIComponent uiComponent, UGuiForm uiForm)
        {
            uiComponent.CloseUIForm(uiForm.UIForm);
        }

        public static int? OpenUIForm(this UIComponent uiComponent, UIFormId uiFormId, object userData = null)
        {
            return uiComponent.OpenUIForm((int)uiFormId, userData);
        }

        public static int? OpenUIForm(this UIComponent uiComponent, int uiFormId, object userData = null)
        {
            IDataTable<DRUIForm> dtUIForm = GameEntry.DataTable.GetDataTable<DRUIForm>();
            DRUIForm drUIForm = dtUIForm.GetDataRow(uiFormId);
            if (drUIForm == null)
            {
                Log.Warning("Can not load UI form '{0}' from data table.", uiFormId.ToString());
                return null;
            }

            string assetName = AssetUtility.GetUIFormAsset(drUIForm.AssetName);
            if (!drUIForm.AllowMultiInstance)
            {
                if (uiComponent.IsLoadingUIForm(assetName))
                {
                    return null;
                }

                if (uiComponent.HasUIForm(assetName))
                {
                    return null;
                }
            }

            return uiComponent.OpenUIForm(assetName, drUIForm.UIGroupName, Constant.AssetPriority.UIFormAsset, drUIForm.PauseCoveredUIForm, userData);
        }

        public static void OpenDialog(this UIComponent uiComponent, DialogParams dialogParams)
        {
            if (((ProcedureBase)GameEntry.Procedure.CurrentProcedure).UseNativeDialog)
            {
                OpenNativeDialog(dialogParams);
            }
            else
            {
                uiComponent.OpenUIForm(UIFormId.DialogForm, dialogParams);
            }
        }

        private static void OpenNativeDialog(DialogParams dialogParams)
        {
            // TODO：这里应该弹出原生对话框，先简化实现为直接按确认按钮
            if (dialogParams.OnClickConfirm != null)
            {
                dialogParams.OnClickConfirm(dialogParams.UserData);
            }
        }

        #region UI Animation Extensions

        /// <summary>
        /// 为UI表单添加打开动画
        /// </summary>
        /// <param name="uiForm">UI表单</param>
        /// <param name="type">动画类型</param>
        /// <param name="complete">完成回调</param>
        public static void AddOpenAnimation(this UGuiForm uiForm, PopupType type, Action complete = null)
        {
            if (uiForm == null) return;

            TweenCallback action = () => complete?.Invoke();
            
            if (type == PopupType.None)
            {
                action();
                return;
            }

            Transform panel = uiForm.transform.Find("Panel");
            if (panel == null)
            {
                panel = uiForm.transform;
            }

            float dV;
            switch (type)
            {
                case PopupType.MinToMax:
                case PopupType.MaxToMin:
                    dV = type == PopupType.MaxToMin ? 3.0f : 0.1f;
                    Vector3 startScale = new Vector3(dV, dV, dV);
                    Vector3 endScale = Vector3.one;
                    panel.localScale = startScale;
                    panel.DOScale(endScale, 0.25f).SetEase(Ease.OutBack).OnComplete(action);
                    break;

                case PopupType.LeftToRight:
                case PopupType.RightToLeft:
                    dV = 1000f;
                    if (type == PopupType.LeftToRight)
                    {
                        dV *= -1;
                    }
                    float startPosX = dV;
                    float endPosX = panel.localPosition.x;
                    panel.SetLocalPositionX(startPosX);
                    panel.DOLocalMoveX(endPosX, 0.5f).SetEase(Ease.OutSine).OnComplete(action);
                    break;

                case PopupType.TopToBottom:
                case PopupType.BottomToTop:
                    dV = 1000f;
                    if (type == PopupType.BottomToTop)
                    {
                        dV *= -1;
                    }
                    float startPosY = dV;
                    float endPosY = panel.localPosition.y;
                    panel.SetLocalPositionY(startPosY);
                    panel.DOLocalMoveY(endPosY, 0.25f).SetEase(Ease.OutSine).OnComplete(action);
                    break;
            }
        }

        /// <summary>
        /// 为UI表单添加关闭动画
        /// </summary>
        /// <param name="uiForm">UI表单</param>
        /// <param name="type">动画类型</param>
        /// <param name="complete">完成回调</param>
        public static void AddCloseAnimation(this UGuiForm uiForm, PopupType type, Action complete = null)
        {
            if (uiForm == null) return;

            TweenCallback action = () => complete?.Invoke();
            
            if (type == PopupType.None)
            {
                action();
                return;
            }

            Transform panel = uiForm.transform.Find("Panel");
            if (panel == null)
            {
                panel = uiForm.transform;
            }

            float dV;
            switch (type)
            {
                case PopupType.MinToMax:
                case PopupType.MaxToMin:
                    dV = type == PopupType.MaxToMin ? 3.0f : 1f;
                    Vector3 startScale = new Vector3(dV, dV, dV);
                    Vector3 endScale = Vector3.zero;
                    panel.localScale = startScale;
                    panel.DOScale(endScale, 0.25f).SetEase(Ease.InBack).OnComplete(action);
                    break;

                case PopupType.LeftToRight:
                case PopupType.RightToLeft:
                    dV = -1000f;
                    if (type == PopupType.LeftToRight)
                    {
                        dV *= -1;
                    }
                    float endPosX = dV;
                    panel.DOLocalMoveX(endPosX, 0.25f).SetEase(Ease.InSine).OnComplete(action);
                    break;

                case PopupType.TopToBottom:
                case PopupType.BottomToTop:
                    dV = -1000f;
                    if (type == PopupType.BottomToTop)
                    {
                        dV *= -1;
                    }
                    float endPosY = dV;
                    panel.DOLocalMoveY(endPosY, 0.25f).SetEase(Ease.InBack).OnComplete(action);
                    break;
            }
        }

        /// <summary>
        /// 设置Transform的本地X坐标
        /// </summary>
        private static void SetLocalPositionX(this Transform transform, float x)
        {
            Vector3 position = transform.localPosition;
            position.x = x;
            transform.localPosition = position;
        }

        /// <summary>
        /// 设置Transform的本地Y坐标
        /// </summary>
        private static void SetLocalPositionY(this Transform transform, float y)
        {
            Vector3 position = transform.localPosition;
            position.y = y;
            transform.localPosition = position;
        }

        #endregion
    }
}