using System.IO.Abstractions;

namespace BuildTools.Extensions;

public static class PathExtensions
{
    extension(IPath _)
    {
        /// <summary>
        /// Compara se dois caminhos de diretórios representam o mesmo local.
        /// </summary>
        /// <param name="path1">Primeiro diretório.</param>
        /// <param name="path2">Segundo diretório.</param>
        /// <returns>True se forem equivalentes, false caso contrário.</returns>
        // ReSharper disable once MemberCanBeMadeStatic.Global
        public bool PathIsTheSame(string path1, string path2)
        {
            var fullPath1 = Path.GetFullPath(path1).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var fullPath2 = Path.GetFullPath(path2).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return string.Equals(fullPath1, fullPath2, StringComparison.OrdinalIgnoreCase);
        }
    }
}
