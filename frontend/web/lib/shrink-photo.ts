const MAX_SIDE = 800;

/**
 * Shrinks a photo to at most 800 px on its longest side and saves it as JPEG. Phone photos are often several MB;
 * this keeps uploads quick on mobile data, and redrawing drops the photo's hidden details (EXIF), such as the
 * location where it was taken. Returns the original file if the browser cannot read it.
 */
export async function shrinkPhoto(file: File): Promise<Blob> {
  try {
    const bitmap = await createImageBitmap(file);
    const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
    const canvas = document.createElement("canvas");
    canvas.width = Math.round(bitmap.width * scale);
    canvas.height = Math.round(bitmap.height * scale);
    canvas.getContext("2d")?.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close();
    const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, "image/jpeg", 0.85));
    return blob ?? file;
  } catch {
    return file;
  }
}
