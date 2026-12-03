package com.utlport.launcher;

import android.app.Activity;
import android.app.Fragment;
import android.app.FragmentManager;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import com.unity3d.player.UnityPlayer;

import java.io.BufferedInputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.zip.ZipEntry;
import java.util.zip.ZipInputStream;

/**
 * Fragment headless para seletor nativo do Android (SAF):
 * - Importar ZIP de AssetBundles (ACTION_OPEN_DOCUMENT)
 * - Importar save utl.sav (ACTION_OPEN_DOCUMENT)
 * - Exportar save utl.sav (ACTION_CREATE_DOCUMENT)
 * Sem precisar de permissoes de armazenamento nem editar o AndroidManifest.xml.
 */
public class UTLZipPickerFragment extends Fragment {
    private static final int REQ_PICK_ZIP = 49211;
    private static final int REQ_IMPORT_SAVE = 49212;
    private static final int REQ_EXPORT_SAVE = 49213;
    private static final String FRAG_TAG = "UTLZipPickerFragmentTag";

    private String mode;
    private String targetPath;
    private String unityObjectName;

    public static void openZipPicker(final String destDir, final String callbackGo) {
        launch("zip", destDir, callbackGo);
    }

    public static void openSaveImportPicker(final String destSavePath, final String callbackGo) {
        launch("import_save", destSavePath, callbackGo);
    }

    public static void openSaveExportPicker(final String srcSavePath, final String callbackGo) {
        launch("export_save", srcSavePath, callbackGo);
    }

    private static void launch(final String mode, final String path, final String callbackGo) {
        final Activity act = UnityPlayer.currentActivity;
        if (act == null) return;
        act.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    FragmentManager fm = act.getFragmentManager();
                    Fragment old = fm.findFragmentByTag(FRAG_TAG);
                    if (old != null) {
                        fm.beginTransaction().remove(old).commitAllowingStateLoss();
                    }
                    UTLZipPickerFragment frag = new UTLZipPickerFragment();
                    Bundle args = new Bundle();
                    args.putString("mode", mode);
                    args.putString("targetPath", path);
                    args.putString("callbackGo", callbackGo);
                    frag.setArguments(args);
                    fm.beginTransaction().add(frag, FRAG_TAG).commitAllowingStateLoss();
                } catch (Exception e) {
                    String cb = "zip".equals(mode) ? "OnNativeExtractError" : "OnNativeSaveError";
                    UnityPlayer.UnitySendMessage(callbackGo, cb, "Falha ao abrir seletor: " + e.getMessage());
                }
            }
        });
    }

    @Override
    public void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        if (getArguments() != null) {
            mode = getArguments().getString("mode", "zip");
            targetPath = getArguments().getString("targetPath");
            unityObjectName = getArguments().getString("callbackGo");
        }
        try {
            if ("import_save".equals(mode)) {
                Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
                intent.addCategory(Intent.CATEGORY_OPENABLE);
                intent.setType("*/*");
                startActivityForResult(intent, REQ_IMPORT_SAVE);
            } else if ("export_save".equals(mode)) {
                Intent intent = new Intent(Intent.ACTION_CREATE_DOCUMENT);
                intent.addCategory(Intent.CATEGORY_OPENABLE);
                intent.setType("application/octet-stream");
                intent.putExtra(Intent.EXTRA_TITLE, "utl.sav");
                startActivityForResult(intent, REQ_EXPORT_SAVE);
            } else {
                Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
                intent.addCategory(Intent.CATEGORY_OPENABLE);
                intent.setType("*/*");
                String[] mimes = new String[] { "application/zip", "application/x-zip-compressed", "application/octet-stream" };
                intent.putExtra(Intent.EXTRA_MIME_TYPES, mimes);
                startActivityForResult(intent, REQ_PICK_ZIP);
            }
        } catch (Exception e) {
            String cb = "zip".equals(mode) ? "OnNativeExtractError" : "OnNativeSaveError";
            send(cb, "Erro no Intent: " + e.getMessage());
            detachSelf();
        }
    }

    @Override
    public void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);

        if (requestCode == REQ_PICK_ZIP) {
            if (resultCode != Activity.RESULT_OK || data == null || data.getData() == null) {
                send("OnNativeExtractCancelled", "");
                detachSelf();
                return;
            }
            handleZipExtract(data.getData());
        } else if (requestCode == REQ_IMPORT_SAVE) {
            if (resultCode != Activity.RESULT_OK || data == null || data.getData() == null) {
                send("OnNativeSaveCancelled", "");
                detachSelf();
                return;
            }
            handleSaveImport(data.getData());
        } else if (requestCode == REQ_EXPORT_SAVE) {
            if (resultCode != Activity.RESULT_OK || data == null || data.getData() == null) {
                send("OnNativeSaveCancelled", "");
                detachSelf();
                return;
            }
            handleSaveExport(data.getData());
        }
    }

    private void handleZipExtract(final Uri uri) {
        final Activity act = getActivity();
        final String dest = targetPath;
        send("OnNativeExtractProgress", "0|Lendo arquivo ZIP selecionado...");

        new Thread(new Runnable() {
            @Override
            public void run() {
                InputStream raw = null;
                ZipInputStream zis = null;
                try {
                    File outRoot = new File(dest);
                    if (!outRoot.exists()) outRoot.mkdirs();

                    raw = act.getContentResolver().openInputStream(uri);
                    if (raw == null) {
                        send("OnNativeExtractError", "Nao foi possivel abrir o arquivo selecionado.");
                        return;
                    }
                    zis = new ZipInputStream(new BufferedInputStream(raw, 65536));
                    byte[] buf = new byte[65536];
                    int count = 0;
                    ZipEntry entry;
                    while ((entry = zis.getNextEntry()) != null) {
                        if (entry.isDirectory()) {
                            zis.closeEntry();
                            continue;
                        }
                        String name = new File(entry.getName()).getName();
                        if (name == null || name.length() == 0 || name.endsWith(".meta")) {
                            zis.closeEntry();
                            continue;
                        }
                        File outFile = new File(outRoot, name);
                        FileOutputStream fos = new FileOutputStream(outFile);
                        try {
                            int n;
                            while ((n = zis.read(buf)) > 0) {
                                fos.write(buf, 0, n);
                            }
                        } finally {
                            fos.close();
                        }
                        zis.closeEntry();
                        count++;
                        if (count <= 5 || count % 3 == 0) {
                            send("OnNativeExtractProgress", count + "|Extraindo (" + count + "): " + name);
                        }
                    }
                    if (count == 0) {
                        send("OnNativeExtractError", "O arquivo selecionado nao contem bundles validos.");
                    } else {
                        send("OnNativeExtractDone", String.valueOf(count));
                    }
                } catch (Exception e) {
                    send("OnNativeExtractError", "Erro ao extrair ZIP: " + e.getMessage());
                } finally {
                    try { if (zis != null) zis.close(); } catch (Exception ignored) {}
                    try { if (raw != null) raw.close(); } catch (Exception ignored) {}
                    detachSelf();
                }
            }
        }).start();
    }

    private void handleSaveImport(final Uri uri) {
        final Activity act = getActivity();
        final String dest = targetPath;

        new Thread(new Runnable() {
            @Override
            public void run() {
                InputStream inp = null;
                FileOutputStream out = null;
                try {
                    File destFile = new File(dest);
                    File parent = destFile.getParentFile();
                    if (parent != null && !parent.exists()) parent.mkdirs();

                    // Backup automatico de seguranca antes de sobrescrever
                    if (destFile.exists() && destFile.length() > 0) {
                        copyFile(destFile, new File(dest + ".bak"));
                    }

                    inp = act.getContentResolver().openInputStream(uri);
                    if (inp == null) {
                        send("OnNativeSaveError", "Nao foi possivel abrir o arquivo utl.sav selecionado.");
                        return;
                    }
                    File tmpFile = new File(dest + ".tmp");
                    out = new FileOutputStream(tmpFile);
                    byte[] buf = new byte[16384];
                    int n;
                    long total = 0;
                    while ((n = inp.read(buf)) > 0) {
                        out.write(buf, 0, n);
                        total += n;
                    }
                    out.flush();
                    out.close();
                    out = null;

                    if (total == 0) {
                        tmpFile.delete();
                        send("OnNativeSaveError", "Arquivo selecionado esta vazio (0 bytes).");
                        return;
                    }

                    if (destFile.exists()) destFile.delete();
                    if (!tmpFile.renameTo(destFile)) {
                        copyFile(tmpFile, destFile);
                        tmpFile.delete();
                    }

                    send("OnNativeSaveDone", "Save utl.sav importado (" + formatSize(total) + ")! Backup anterior salvo.");
                } catch (Exception e) {
                    send("OnNativeSaveError", "Erro ao importar save: " + e.getMessage());
                } finally {
                    try { if (inp != null) inp.close(); } catch (Exception ignored) {}
                    try { if (out != null) out.close(); } catch (Exception ignored) {}
                    detachSelf();
                }
            }
        }).start();
    }

    private void handleSaveExport(final Uri uri) {
        final Activity act = getActivity();
        final String src = targetPath;

        new Thread(new Runnable() {
            @Override
            public void run() {
                FileInputStream inp = null;
                OutputStream out = null;
                try {
                    File srcFile = new File(src);
                    if (!srcFile.exists() || srcFile.length() == 0) {
                        send("OnNativeSaveError", "Nenhum arquivo utl.sav encontrado para exportar.");
                        return;
                    }
                    inp = new FileInputStream(srcFile);
                    out = act.getContentResolver().openOutputStream(uri, "w");
                    if (out == null) {
                        send("OnNativeSaveError", "Nao foi possivel gravar no destino selecionado.");
                        return;
                    }
                    byte[] buf = new byte[16384];
                    int n;
                    long total = 0;
                    while ((n = inp.read(buf)) > 0) {
                        out.write(buf, 0, n);
                        total += n;
                    }
                    out.flush();
                    send("OnNativeSaveDone", "Save utl.sav exportado com sucesso (" + formatSize(total) + ")!");
                } catch (Exception e) {
                    send("OnNativeSaveError", "Erro ao exportar save: " + e.getMessage());
                } finally {
                    try { if (inp != null) inp.close(); } catch (Exception ignored) {}
                    try { if (out != null) out.close(); } catch (Exception ignored) {}
                    detachSelf();
                }
            }
        }).start();
    }

    private static void copyFile(File src, File dst) throws Exception {
        FileInputStream in = new FileInputStream(src);
        FileOutputStream out = new FileOutputStream(dst);
        try {
            byte[] buf = new byte[16384];
            int n;
            while ((n = in.read(buf)) > 0) {
                out.write(buf, 0, n);
            }
            out.flush();
        } finally {
            try { in.close(); } catch (Exception ignored) {}
            try { out.close(); } catch (Exception ignored) {}
        }
    }

    private static String formatSize(long bytes) {
        if (bytes < 1024) return bytes + " B";
        return String.format("%.1f KB", bytes / 1024.0);
    }

    private void send(String method, String msg) {
        if (unityObjectName != null && unityObjectName.length() > 0) {
            UnityPlayer.UnitySendMessage(unityObjectName, method, msg != null ? msg : "");
        }
    }

    private void detachSelf() {
        final Activity act = getActivity();
        if (act == null) return;
        act.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    FragmentManager fm = act.getFragmentManager();
                    fm.beginTransaction().remove(UTLZipPickerFragment.this).commitAllowingStateLoss();
                } catch (Exception ignored) {}
            }
        });
    }
}
