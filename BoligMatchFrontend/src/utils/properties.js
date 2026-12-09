export const getThumbnail = (images) => {
  if (!images || images.length === 0) {
    return "https://images.unsplash.com/photo-1505691938895-1758d7feb511?auto=format&fit=crop&w=1200&q=80";
  }

  return images[0];
};
