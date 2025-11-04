//------------------------------------------------------------
// Game Framework
// Copyright © 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
// Feedback: mailto:ellan@gameframework.cn
//------------------------------------------------------------

using System;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityGameFramework.Runtime;

namespace StarForce
{
    public class MenuForm : UGuiForm
    {
        [SerializeField]
        private GameObject m_QuitButton = null;

        private ProcedureMenu m_ProcedureMenu = null;

        public void OnStartButtonClick()
        {
            m_ProcedureMenu.StartGame();
        }

        public async void OnSettingButtonClick()
        {
            GameEntry.UI.OpenUIForm(UIFormId.SettingForm);
            
            // 使用DOTween的异步等待
            await WaitForUIFormWithDOTween(UIFormId.SettingForm);
            UGuiForm uGuiForm = GameEntry.UI.GetUIForm(UIFormId.SettingForm);
            uGuiForm.AddOpenAnimation(PopupType.MinToMax);
        }
        


        private async Task WaitForUIFormWithDOTween(UIFormId uiFormId)
        {
            float timeout = 3f; // 3秒超时
            float elapsed = 0f;
    
            while (elapsed < timeout)
            {
                if (GameEntry.UI.HasUIForm(uiFormId))
                {
                    // 等待一帧确保UI完全初始化
                    await DOTween.Sequence().AppendInterval(0.1f).AsyncWaitForCompletion();
                    return;
                }
        
                // 每0.1秒检查一次
                await DOTween.Sequence().AppendInterval(0.1f).AsyncWaitForCompletion();
                elapsed += 0.1f;
            }
    
            throw new TimeoutException($"等待UI表单 {uiFormId} 加载超时");
        }
        
        public void OnAboutButtonClick()
        {
            GameEntry.UI.OpenUIForm(UIFormId.AboutForm);
        }

        public void OnQuitButtonClick()
        {
            GameEntry.UI.OpenDialog(new DialogParams()
            {
                Mode = 2,
                Title = GameEntry.Localization.GetString("AskQuitGame.Title"),
                Message = GameEntry.Localization.GetString("AskQuitGame.Message"),
                OnClickConfirm = delegate (object userData) { UnityGameFramework.Runtime.GameEntry.Shutdown(ShutdownType.Quit); },
            });
        }

#if UNITY_2017_3_OR_NEWER
        protected override void OnOpen(object userData)
#else
        protected internal override void OnOpen(object userData)
#endif
        {
            base.OnOpen(userData);

            m_ProcedureMenu = (ProcedureMenu)userData;
            if (m_ProcedureMenu == null)
            {
                Log.Warning("ProcedureMenu is invalid when open MenuForm.");
                return;
            }

            m_QuitButton.SetActive(Application.platform != RuntimePlatform.IPhonePlayer);
        }

#if UNITY_2017_3_OR_NEWER
        protected override void OnClose(bool isShutdown, object userData)
#else
        protected internal override void OnClose(bool isShutdown, object userData)
#endif
        {
            m_ProcedureMenu = null;

            base.OnClose(isShutdown, userData);
        }
    }
}
