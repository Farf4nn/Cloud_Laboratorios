using System;
using UnityEngine;
using UnityEngine.UnityConsent;
using Unity.Services.Core;

namespace Cloud2026.Services
{
    public sealed class Lab13AnalyticsConsent : MonoBehaviour
    {
        private const string ConsentKey="labs13.analytics.consent";
        public bool HasExplicitConsent => PlayerPrefs.GetInt(ConsentKey,0)==1;
        public void GrantConsent()
        {
            PlayerPrefs.SetInt(ConsentKey,1); PlayerPrefs.Save();
#if UGS_ANALYTICS_AVAILABLE
            EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent=ConsentStatus.Granted });
#endif
        }
        public void RevokeConsent()
        {
            PlayerPrefs.SetInt(ConsentKey,0); PlayerPrefs.Save();
#if UGS_ANALYTICS_AVAILABLE
            EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent=ConsentStatus.Denied });
#endif
        }
        public void RecordTypedEvent(string eventName,string stringField,string stringValue,string intField,int intValue)
        {
            if(!HasExplicitConsent) return;
#if UGS_ANALYTICS_AVAILABLE
            Unity.Services.Analytics.AnalyticsService.Instance.RecordEvent(new LabsEvent(eventName,stringField,stringValue,intField,intValue));
#else
            Debug.LogWarning("Analytics SDK no disponible; no se envió ningún evento.");
#endif
        }
#if UGS_ANALYTICS_AVAILABLE
        private sealed class LabsEvent : Unity.Services.Analytics.Event
        {
            public LabsEvent(string name,string stringField,string stringValue,string intField,int intValue):base(name)
            { SetParameter(stringField,stringValue); SetParameter(intField,intValue); }
        }
#endif
    }
}

