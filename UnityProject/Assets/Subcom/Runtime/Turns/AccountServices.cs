using System;

namespace Subcom.Turns
{
    /// <summary>
    /// 로그인과 서버 백업 SDK의 경계. 콜백은 Unity 메인 스레드에서 부른다.
    /// 토큰과 계정 정보는 공급자가 관리하며 게임은 저장하지 않는다.
    /// </summary>
    public interface IAccountServices
    {
        bool SignedIn { get; }
        void SignIn(Action<bool> completed);
        void SignOut(Action<bool> completed);
        void Backup(string record, Action<bool> completed);

        // 성공했고 서버에 백업이 없으면 빈 문자열을 돌려준다.
        void Fetch(Action<bool, string> completed);
        // 성공하면 로그아웃 상태가 되며, 앞서 받은 업로드로 서버 백업을 다시 만들지 않는다.
        void DeleteAccount(Action<bool> completed);
    }

    public static class AccountServices
    {
        public static IAccountServices Provider { get; set; }
    }
}
