using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CaseUnknown.Chat
{
    /// <summary>
    /// 플레이어 개인 메모를 로컬 파일에만 보관하는 저장소.
    /// 네트워크로 절대 전송하지 않으며, 채팅 데이터 및 사건 진실 데이터와 완전히 분리된다.
    /// </summary>
    public sealed class LocalMemoStore
    {
        public const int MaxMemoLength = 4000;

        private readonly string _memoFilePath;
        private readonly List<string> _entries = new List<string>();

        public string MemoFilePath => _memoFilePath;
        public IReadOnlyList<string> Entries => _entries;

        public LocalMemoStore(string memoFilePath)
        {
            if (string.IsNullOrWhiteSpace(memoFilePath))
            {
                throw new ArgumentException("개인 메모 파일 경로가 비어 있습니다.", nameof(memoFilePath));
            }
            _memoFilePath = memoFilePath;
        }

        /// <summary>
        /// 메모 한 줄을 로컬 목록에 추가하고 파일에 저장한다.
        /// </summary>
        public bool AddEntry(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string trimmed = text.Trim();
            if (trimmed.Length > MaxMemoLength)
            {
                return false;
            }

            _entries.Add(trimmed);
            SaveToDisk();
            return true;
        }

        /// <summary>
        /// 로컬 메모 파일을 읽어온다. 파일이 없으면 빈 상태를 유지한다.
        /// </summary>
        public void LoadFromDisk()
        {
            _entries.Clear();
            if (!File.Exists(_memoFilePath))
            {
                return;
            }

            string[] lines = File.ReadAllLines(_memoFilePath, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    _entries.Add(lines[i]);
                }
            }
        }

        /// <summary>
        /// 현재 메모 내용을 로컬에 저장한다.
        /// </summary>
        public void SaveToDisk()
        {
            string dir = Path.GetDirectoryName(_memoFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllLines(_memoFilePath, _entries, Encoding.UTF8);
        }

        /// <summary>
        /// 게임 종료 또는 새 사건 시작 시 로컬 메모를 비운다.
        /// </summary>
        public void Clear()
        {
            _entries.Clear();
            if (File.Exists(_memoFilePath))
            {
                File.Delete(_memoFilePath);
            }
        }
    }
}
