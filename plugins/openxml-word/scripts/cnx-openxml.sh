#!/usr/bin/env sh
set -eu

VERSION="1.0.1"
TAG="openxml-v${VERSION}"
REPO="${CNX_OPENXML_REPO:-vibeunion/codex-native-marketplace}"

if [ -n "${CNX_OPENXML_BIN:-}" ] && [ -x "${CNX_OPENXML_BIN}" ]; then
  exec "${CNX_OPENXML_BIN}" "$@"
fi

SCRIPT_DIR="$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)"
PLUGIN_ROOT="$(CDPATH= cd -- "${SCRIPT_DIR}/.." && pwd)"

OS_RAW="$(uname -s)"
ARCH_RAW="$(uname -m)"
EXE_EXT=""
ARCHIVE_EXT="tar.gz"

case "${OS_RAW}" in
  Darwin) PLATFORM="darwin" ;;
  Linux)  PLATFORM="linux" ;;
  MINGW*|MSYS*|CYGWIN*|Windows_NT)
    PLATFORM="win32"
    EXE_EXT=".exe"
    ARCHIVE_EXT="zip"
    ;;
  *)
    echo "cnx-openxml: unsupported OS '${OS_RAW}'" >&2
    exit 1
    ;;
esac

case "${ARCH_RAW}" in
  arm64|aarch64) ARCH="arm64" ;;
  x86_64|amd64)  ARCH="x64" ;;
  *)
    echo "cnx-openxml: unsupported CPU architecture '${ARCH_RAW}'" >&2
    exit 1
    ;;
esac

ASSET_STEM="cnx-openxml-${PLATFORM}-${ARCH}"
BUNDLED_BIN="${PLUGIN_ROOT}/bin/${ASSET_STEM}${EXE_EXT}"
if [ -x "${BUNDLED_BIN}" ]; then
  exec "${BUNDLED_BIN}" "$@"
fi

CACHE_HOME="${HOME:-${USERPROFILE:-/tmp}}"
CACHE_DIR="${CACHE_HOME}/.codex-native/bin"
CACHED_BIN="${CACHE_DIR}/${ASSET_STEM}-v${VERSION}${EXE_EXT}"
if [ -x "${CACHED_BIN}" ]; then
  exec "${CACHED_BIN}" "$@"
fi

mkdir -p "${CACHE_DIR}"
TMP_WORK="$(mktemp -d "${CACHE_DIR}/.dl-${ASSET_STEM}.XXXXXX")"
cleanup() {
  rm -rf "${TMP_WORK}"
}
trap cleanup EXIT INT TERM

ARCHIVE_NAME="${ASSET_STEM}.${ARCHIVE_EXT}"
DIRECT_BASE="https://github.com/${REPO}/releases/download/${TAG}"
CANDIDATE_BASES="${DIRECT_BASE} https://gh-proxy.com/${DIRECT_BASE}"

CURL_CA_ARGS=""
for ca in "${SSL_CERT_FILE:-}" /etc/ssl/cert.pem /etc/ssl/certs/ca-certificates.crt /etc/pki/tls/certs/ca-bundle.crt; do
  if [ -n "${ca}" ] && [ -f "${ca}" ]; then
    CURL_CA_ARGS="--cacert ${ca}"
    break
  fi
done

fetch_url() {
  url="$1"
  out="$2"
  # shellcheck disable=SC2086
  curl -fsSL --connect-timeout 10 --max-time 90 ${CURL_CA_ARGS} -o "${out}" "${url}"
}

sha256_file() {
  file="$1"
  if command -v shasum >/dev/null 2>&1; then
    shasum -a 256 "${file}" | awk '{print $1}'
  elif command -v sha256sum >/dev/null 2>&1; then
    sha256sum "${file}" | awk '{print $1}'
  elif command -v openssl >/dev/null 2>&1; then
    openssl dgst -sha256 "${file}" | awk '{print $NF}'
  else
    echo ""
  fi
}

DOWNLOADED=0
for base in ${CANDIDATE_BASES}; do
  if fetch_url "${base}/SHA256SUMS" "${TMP_WORK}/SHA256SUMS" 2>/dev/null \
     && fetch_url "${base}/${ARCHIVE_NAME}" "${TMP_WORK}/${ARCHIVE_NAME}" 2>/dev/null; then
    EXPECTED="$(grep " ${ARCHIVE_NAME}\$" "${TMP_WORK}/SHA256SUMS" | awk '{print $1}' | head -n 1 || true)"
    if [ -n "${EXPECTED}" ]; then
      ACTUAL="$(sha256_file "${TMP_WORK}/${ARCHIVE_NAME}")"
      if [ -n "${ACTUAL}" ] && [ "${ACTUAL}" != "${EXPECTED}" ]; then
        echo "cnx-openxml: SHA-256 mismatch from ${base} (expected ${EXPECTED}, got ${ACTUAL})" >&2
        continue
      fi
      DOWNLOADED=1
      break
    fi
  fi
done

if [ "${DOWNLOADED}" -eq 1 ]; then
  tar -xf "${TMP_WORK}/${ARCHIVE_NAME}" -C "${TMP_WORK}"
  EXTRACTED="${TMP_WORK}/cnx-openxml${EXE_EXT}"
  if [ ! -f "${EXTRACTED}" ]; then
    EXTRACTED="${TMP_WORK}/${ASSET_STEM}${EXE_EXT}"
  fi
  chmod 0755 "${EXTRACTED}" 2>/dev/null || true
  if [ "${PLATFORM}" = "darwin" ] && command -v xattr >/dev/null 2>&1; then
    xattr -d com.apple.quarantine "${EXTRACTED}" 2>/dev/null || true
  fi
  mv -f "${EXTRACTED}" "${CACHED_BIN}"
  cleanup
  trap - EXIT INT TERM
  exec "${CACHED_BIN}" "$@"
fi

LOCAL_PROJ="${PLUGIN_ROOT}/../../tools/cnx-openxml/Cnx.OpenXml.csproj"
if [ -f "${LOCAL_PROJ}" ] && command -v dotnet >/dev/null 2>&1; then
  exec dotnet run --project "${LOCAL_PROJ}" -c Release -- "$@"
fi

echo "cnx-openxml: failed to download prebuilt NativeAOT binary (${ASSET_STEM}, ${TAG}) from GitHub Releases and no local dotnet SDK fallback found." >&2
exit 1
