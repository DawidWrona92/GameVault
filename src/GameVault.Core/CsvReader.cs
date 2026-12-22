using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GameVault.Core
{
    internal sealed class CsvReader : IDisposable
    {
        private enum FieldState
        {
            Start,
            Unquoted,
            Quoted,
            ClosedQuote
        }

        private readonly StreamReader input;
        private long nextLine = 1;

        public CsvReader(string path, Encoding encoding)
        {
            input = new StreamReader(path, encoding, false);
        }

        public bool TryRead(out string[] fields, out long line, out string error)
        {
            while (input.Peek() >= 0)
            {
                line = nextLine;
                fields = ReadRecord(out error);
                if (error != null || fields.Length != 0)
                    return true;
            }

            line = nextLine;
            fields = null;
            error = null;
            return false;
        }

        private string[] ReadRecord(out string error)
        {
            var fields = new List<string>();
            var field = new StringBuilder();
            var state = FieldState.Start;
            error = null;

            while (input.Peek() >= 0)
            {
                char character = (char)input.Read();
                if (character == '\r' || character == '\n')
                {
                    bool crlf = character == '\r' && input.Peek() == '\n';
                    if (crlf)
                        input.Read();
                    nextLine++;
                    if (state != FieldState.Quoted)
                        break;
                    field.Append(character);
                    if (crlf)
                        field.Append('\n');
                    continue;
                }

                if (character == ';' && state != FieldState.Quoted)
                {
                    fields.Add(field.ToString());
                    field.Clear();
                    state = FieldState.Start;
                    continue;
                }

                switch (state)
                {
                    case FieldState.Start:
                        if (character == '"')
                            state = FieldState.Quoted;
                        else
                        {
                            field.Append(character);
                            state = FieldState.Unquoted;
                        }
                        break;
                    case FieldState.Unquoted:
                        if (character == '"')
                            return InvalidRecord(out error);
                        field.Append(character);
                        break;
                    case FieldState.Quoted:
                        if (character == '"')
                            state = FieldState.ClosedQuote;
                        else
                            field.Append(character);
                        break;
                    case FieldState.ClosedQuote:
                        if (character != '"')
                            return InvalidRecord(out error);
                        field.Append('"');
                        state = FieldState.Quoted;
                        break;
                }
            }

            if (state == FieldState.Quoted)
            {
                error = "Niezamknięte pole w cudzysłowie.";
                return null;
            }

            if (fields.Count == 0 && state != FieldState.ClosedQuote && string.IsNullOrWhiteSpace(field.ToString()))
                return Array.Empty<string>();

            fields.Add(field.ToString());
            return fields.ToArray();
        }

        private string[] InvalidRecord(out string error)
        {
            if (input.ReadLine() != null)
                nextLine++;
            error = "Niepoprawne cytowanie pola CSV.";
            return null;
        }

        public void Dispose() => input.Dispose();
    }
}
